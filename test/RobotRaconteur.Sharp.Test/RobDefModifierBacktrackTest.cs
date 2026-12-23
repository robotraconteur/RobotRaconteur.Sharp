using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-V140-22): the member modifier regexes matched each parameter as INT|HEX|FLOAT|NAME,
    // and every integer is also a float, so a parameter list that does not match was tried 2^N ways. The modifier
    // regex runs when a definition is parsed, and clients parse the service definitions they pull, so a one line
    // member such as "property double p [x(1,1,...,1,+)]" took minutes
    // cSpell: ignore modbacktrack
    public static class RobDefModifierBacktrackTest
    {
        // The regexes before the fix, to check that the new ones accept and capture the same
        const string OLD_PARSE = "^[ \\t]*" + RR_NAME + "(?:\\([ \\t]*(?:" + RR_NUMBER + "|" + RR_NAME + ")[ \\t]*(?:,[ \\t]*(?:" + RR_NUMBER + "|" + RR_NAME + "))*[ \\t]*\\))?";
        const string OLD_VERIFY = "^[ \\t]*" + RR_NAME + "(?:\\([ \\t]*((?:" + RR_NUMBER + "|" + RR_NAME + ")[ \\t]*(?:,[ \\t]*(?:" + RR_NUMBER + "|" + RR_NAME + "))*)[ \\t]*\\))?";
        const string NEW_PARSE = "^[ \\t]*" + RR_NAME + "(?:\\([ \\t]*" + RR_PARAM + "(?>[ \\t]*)(?:,[ \\t]*" + RR_PARAM + ")*[ \\t]*\\))?";
        const string NEW_VERIFY = "^[ \\t]*" + RR_NAME + "(?:\\([ \\t]*(" + RR_PARAM + "(?>[ \\t]*)(?:,[ \\t]*" + RR_PARAM + ")*)[ \\t]*\\))?";
        const string RR_NAME = "[a-zA-Z](?:\\w*[a-zA-Z0-9])?";
        const string RR_INT = "[+\\-]?\\d+";
        const string RR_HEX = "[+\\-]?0x[\\da-fA-F]+";
        const string RR_FLOAT = "[+\\-]?(?:(?:0|[1-9]\\d*)(?:\\.\\d*)?|(?:\\.\\d+))(?:[eE][+\\-]?\\d+)?";
        const string RR_NUMBER = "(?:" + RR_INT + "|" + RR_HEX + "|" + RR_FLOAT + ")";
        const string RR_PARAM = "(?>(?:" + RR_NUMBER + "|" + RR_NAME + ")(?=[ \\t]*[,)]))";

        static List<Exception> ParseAndVerify(string member)
        {
            var parse_warnings = new List<Exception>();
            var def = new ServiceDefinition();
            def.FromString("service example.modbacktrack\n\nstdver 0.10\n\nobject O\nconstant int32 C 1\n" + member + "\nend\n", ref parse_warnings);
            var warnings = new List<Exception>();
            ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } }, ref warnings);
            return warnings;
        }

        public static void RunTestModifierBacktrack()
        {
            // 40 parameters: 2^40 steps before the fix
            var mod = "x(" + string.Join(",", Enumerable.Repeat("1", 40)) + ",+)";
            string[] mods = { mod, "x(" + string.Join(" , ", Enumerable.Repeat("1", 40)) + " , +)",
                              "x(" + string.Join(",", Enumerable.Repeat("07", 40)) + ",+)" };
            var sw = Stopwatch.StartNew();
            foreach (var m in mods)
            {
                // The modifier does not match: rejected when parsed, and when verified if set in code
                RRAssert.ThrowsException<ServiceDefinitionParseException>(() => ParseAndVerify("property double p [" + m + "]"));
                var parse_warnings = new List<Exception>();
                var def = new ServiceDefinition();
                def.FromString("service example.modbacktrack\n\nstdver 0.10\n\nobject O\nproperty double p [x(1)]\nend\n", ref parse_warnings);
                def.Objects["O"].Members["p"].Modifiers[0] = m;
                var warnings = new List<Exception>();
                RRAssert.ThrowsException<ServiceDefinitionVerifyException>(() => ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } }, ref warnings));
            }
            Console.WriteLine("RobDefModifierBacktrackTest: 40 parameters took {0} ms", sw.ElapsedMilliseconds);
            RRAssert.IsTrue(sw.ElapsedMilliseconds < 5000);

            // Modifier parameters still checked: an unknown name warns, numbers and known constants do not
            RRAssert.IsTrue(ParseAndVerify("property double p [x(1, 25, C)]").All(w => !w.Message.Contains("Could not verify modifier parameters")));
            RRAssert.IsTrue(ParseAndVerify("property double p [x(1, D)]").Any(w => w.Message.Contains("Could not verify modifier parameters")));
            RRAssert.IsTrue(ParseAndVerify("property double p [x(7, D)]").Any(w => w.Message.Contains("Could not verify modifier parameters")));

            // The new regexes accept and capture the same as the old ones
            var old_parse = new Regex(OLD_PARSE);
            var old_verify = new Regex(OLD_VERIFY);
            var new_parse = new Regex(NEW_PARSE);
            var new_verify = new Regex(NEW_VERIFY);
            string[] tokens = { "1", "0", "07", "-3", "+", "2.5", ".5", "1e3", "0x1F", "-0x2", "C", "a_b", "x1", " ", "\t", ",", ")", "(", ".", "e", "0x", "_" };
            var rng = new Random(1234);
            int checked_count = 0;
            for (int i = 0; i < 200000; i++)
            {
                var sb = new StringBuilder("m(");
                int n = rng.Next(0, 8);
                for (int j = 0; j < n; j++)
                {
                    sb.Append(tokens[rng.Next(tokens.Length)]);
                }
                if (rng.Next(4) != 0)
                    sb.Append(')');
                var s = sb.ToString();
                var mo = old_verify.Match(s);
                var mn = new_verify.Match(s);
                bool same = old_parse.Match(s).Value == new_parse.Match(s).Value && mo.Value == mn.Value
                    && mo.Groups[1].Success == mn.Groups[1].Success && mo.Groups[1].Value == mn.Groups[1].Value;
                if (!same)
                {
                    Console.WriteLine("Modifier regex difference for \"{0}\": old \"{1}\" new \"{2}\"", s, mo.Groups[1].Value, mn.Groups[1].Value);
                }
                RRAssert.IsTrue(same);
                checked_count++;
            }
            Console.WriteLine("RobDefModifierBacktrackTest.RunTestModifierBacktrack passed ({0} inputs compared)", checked_count);
        }
    }
}
