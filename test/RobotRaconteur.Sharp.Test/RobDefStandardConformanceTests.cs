using System;
using System.Collections.Generic;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (port of Core #557, CORE-STD-2/3/4/6/7/8): the verifier accepted definitions that the Service
    // Definition standard does not allow: parameter names that are not valid names, object/varobject outside objref,
    // memory members with a container type, a type aliased by more than one using, an implemented object's constants
    // missing from the implementing object, and struct constants declared with a type name instead of "struct".
    // The test vectors are the ones in Core's robdef_test.cpp
    // cSpell: ignore objecttypes memorycontainer dupalias implconst paramnames structconst
    public static class RobDefStandardConformanceTests
    {
        static void Verify(string name, string body, params string[] extra)
        {
            var defs = new Dictionary<string, ServiceDefinition>();
            var def = new ServiceDefinition();
            def.FromString("service example." + name + "\n\nstdver 0.10\n\n" + body);
            defs.Add(def.Name, def);
            foreach (var e in extra)
            {
                var d = new ServiceDefinition();
                d.FromString(e);
                defs.Add(d.Name, d);
            }
            ServiceDefinitionUtil.VerifyServiceDefinitions(defs);
        }

        static void Check(string name, string[] valid_defs, string[] invalid_defs, params string[] extra)
        {
            foreach (var d in valid_defs)
            {
                try
                {
                    Verify(name, d, extra);
                }
                catch (Exception e)
                {
                    Console.WriteLine("Valid definition rejected: " + d + ": " + e.Message);
                    throw;
                }
            }
            foreach (var d in invalid_defs)
            {
                bool rejected = false;
                try
                {
                    Verify(name, d, extra);
                }
                catch (ServiceDefinitionVerifyException)
                {
                    rejected = true;
                }
                catch (ServiceDefinitionParseException)
                {
                    rejected = true;
                }
                if (!rejected)
                {
                    Console.WriteLine("Invalid definition accepted: " + d);
                }
                RRAssert.IsTrue(rejected);
            }
        }

        public static void RunTestStandardConformance()
        {
            // CORE-STD-3: object and varobject only as objref types
            Check("objecttypes",
                new[] { "object O\nobjref varobject a\nobjref O b\nobjref O{int32} c\nend\n" },
                new[] { "struct S\nfield varobject a\nend\n", "struct S\nfield object a\nend\n",
                        "object O\nproperty varobject a\nend\n", "object O\nproperty object a\nend\n",
                        "object O\nfunction varobject f()\nend\n", "object O\nfunction void f(object a)\nend\n",
                        "object O\nevent ev(varobject a)\nend\n", "object O\npipe varobject p\nend\n",
                        "object O\nwire object w\nend\n", "object O\nproperty varobject{list} a\nend\n" });

            // CORE-STD-4: memory members have no container type
            Check("memorycontainer",
                new[] { "object O\nmemory double[] m\nmemory int32[*] m2\nend\n" },
                new[] { "object O\nmemory double[]{list} m\nend\n", "object O\nmemory double[]{int32} m\nend\n",
                        "object O\nmemory double[]{string} m\nend\n", "object O\nmemory int32[*]{list} m\nend\n" });

            // CORE-STD-6: a type is aliased at most once
            Check("dupalias",
                new[] { "import example.imported\n\nusing example.imported.A\nusing example.imported.B as C\n\nstruct S\nfield A a\nfield C c\nend\n" },
                new[] { "import example.imported\n\nusing example.imported.A\nusing example.imported.A as C\n\nstruct S\nfield int32 a\nend\n",
                        "import example.imported\n\nusing example.imported.A as C\nusing example.imported.A as D\n\nstruct S\nfield int32 a\nend\n" },
                "service example.imported\n\nstdver 0.10\n\nstruct A\nfield int32 a\nend\nstruct B\nfield int32 b\nend\n");

            // CORE-STD-7: implements requires the implemented object's constants
            Check("implconst",
                new[] { "object A\nconstant int32 C 1\nconstant string S \"s\"\nproperty int32 p\nend\n\nobject B\nimplements A\nconstant int32 C 1\nconstant string S \"s\"\nconstant double D 2.5\nproperty int32 p\nend\n",
                        "object A\nproperty int32 p\nend\n\nobject B\nimplements A\nconstant int32 C 1\nproperty int32 p\nend\n" },
                new[] { "object A\nconstant int32 C 1\nproperty int32 p\nend\n\nobject B\nimplements A\nproperty int32 p\nend\n",
                        "object A\nconstant int32 C 1\nproperty int32 p\nend\n\nobject B\nimplements A\nconstant int32 C 2\nproperty int32 p\nend\n",
                        "object A\nconstant int32 C 1\nproperty int32 p\nend\n\nobject B\nimplements A\nconstant uint32 C 1\nproperty int32 p\nend\n",
                        "object A\nconstant int32 C 1\nend\n\nobject B\nimplements A\nend\n" });

            // CORE-STD-2: parameter names are checked like other names
            Check("paramnames",
                new[] { "object O\nfunction void f(int32 a, double b_c)\nend\n",
                        "object O\nevent ev(int32 value)\ncallback void cb(int32 value)\nend\n" },
                new[] { "object O\nfunction void f(int32 this)\nend\n", "object O\nfunction void f(int32 rr_a)\nend\n",
                        "object O\nfunction void f(int32 a_)\nend\n", "object O\nfunction void f(int32 _a)\nend\n",
                        "object O\nfunction void f(int32 get_a)\nend\n", "object O\nfunction void f(int32 wire)\nend\n",
                        "object O\nevent ev(int32 async_a)\nend\n", "object O\ncallback void cb(int32 RobotRaconteurA)\nend\n" });

            // CORE-STD-8: struct constants use the struct keyword
            Check("structconst",
                new[] { "constant int32 A 1\nconstant struct S {a: A}\n",
                        "object O\nconstant int32 A 1\nconstant struct S {a: A}\nend\n" },
                new[] { "constant int32 A 1\nconstant Foo S {a: A}\n",
                        "constant int32 A 1\nconstant T S {a: A}\n\nstruct T\nfield int32 a\nend\n",
                        "constant int32 A 1\nconstant example.structconst.T S {a: A}\n",
                        "object O\nconstant int32 A 1\nconstant O S {a: A}\nend\n" });

            Console.WriteLine("RobDefStandardConformanceTests.RunTestStandardConformance passed");
        }
    }
}
