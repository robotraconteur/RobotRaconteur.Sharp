using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-V140-16): the verifier walks over struct constants, pods, namedarrays, imports and
    // implements recurse once per entry of a chain, so a long chain overflowed the stack and killed the process (a
    // 3000 namedarray chain on a 1 MB stack). As Core, chains longer than 64 are rejected
    // cSpell: ignore nestdepth
    public static class RobDefNestingDepthTest
    {
        const string Header = "\n\nstdver 0.10\n\n";

        static Dictionary<string, ServiceDefinition> Defs(params string[] texts)
        {
            var defs = new Dictionary<string, ServiceDefinition>();
            foreach (var t in texts)
            {
                var d = new ServiceDefinition();
                d.FromString(t);
                defs.Add(d.Name, d);
            }
            return defs;
        }

        static string TypeChain(string keyword, int n)
        {
            var sb = new StringBuilder("service example.nestdepth" + keyword + Header);
            sb.Append(keyword + " N0\nfield double x\nend\n");
            for (int i = 1; i < n; i++) sb.Append(keyword + " N" + i + "\nfield N" + (i - 1) + " x\nend\n");
            return sb.ToString();
        }

        static string ConstantChain(int n)
        {
            var sb = new StringBuilder("service example.nestdepthconst" + Header + "constant int32 c0 1\n");
            sb.Append("constant struct s0 {a: c0}\n");
            for (int i = 1; i < n; i++) sb.Append("constant struct s" + i + " {a: s" + (i - 1) + "}\n");
            return sb.ToString();
        }

        static string ImplementsChain(int n)
        {
            var sb = new StringBuilder("service example.nestdepthimpl" + Header);
            for (int i = 0; i < n; i++)
            {
                sb.Append("object O" + i + "\n");
                for (int j = 0; j < i; j++) sb.Append("implements O" + j + "\n");
                sb.Append("end\n");
            }
            return sb.ToString();
        }

        static string[] ImportsChain(int n)
        {
            var r = new string[n];
            r[0] = "service example.nestdepthimp0" + Header + "struct S\nfield double x\nend\n";
            for (int i = 1; i < n; i++)
                r[i] = "service example.nestdepthimp" + i + Header + "import example.nestdepthimp" + (i - 1) + "\n\nstruct S\nfield double x\nend\n";
            return r;
        }

        static bool Rejected(Dictionary<string, ServiceDefinition> defs)
        {
            try
            {
                ServiceDefinitionUtil.VerifyServiceDefinitions(defs);
                return false;
            }
            catch (ServiceDefinitionVerifyException e)
            {
                RRAssert.IsTrue(e.Message.Contains("nested too deep"));
                return true;
            }
        }

        static void Check(string what, Func<int, Dictionary<string, ServiceDefinition>> make)
        {
            bool ok64 = !Rejected(make(64));
            bool rej65 = Rejected(make(65));
            if (!ok64 || !rej65) Console.WriteLine("{0}: 64 accepted {1}, 65 rejected {2}", what, ok64, rej65);
            RRAssert.IsTrue(ok64);
            RRAssert.IsTrue(rej65);
        }

        public static void RunTestNestingDepth()
        {
            Check("namedarray", n => Defs(TypeChain("namedarray", n)));
            Check("pod", n => Defs(TypeChain("pod", n)));
            Check("constant", n => Defs(ConstantChain(n)));
            Check("implements", n => Defs(ImplementsChain(n)));
            Check("imports", n => Defs(ImportsChain(n)));

            // A long chain is rejected, not a stack overflow, on a 1 MB stack (the Windows default)
            foreach (var kw in new[] { "namedarray", "pod" })
            {
                bool rejected = false;
                var th = new Thread(() => { rejected = Rejected(Defs(TypeChain(kw, 30000))); }, 1024 * 1024);
                th.Start();
                th.Join();
                RRAssert.IsTrue(rejected);
            }
            Console.WriteLine("RobDefNestingDepthTest.RunTestNestingDepth passed");
        }
    }
}
