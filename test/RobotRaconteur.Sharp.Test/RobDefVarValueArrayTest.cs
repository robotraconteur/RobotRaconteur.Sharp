using System;
using System.Collections.Generic;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: varvalue has no array forms (varvalue[], varvalue[*]), as in Core's VerifyType. Sharp
    // returned early for varvalue_t without looking at ArrayType, so these definitions verified
    // cSpell: ignore varvaluearray
    public static class RobDefVarValueArrayTest
    {
        static ServiceDefinition Parse(string member)
        {
            var def = new ServiceDefinition();
            def.FromString("service example.varvaluearray\n\nstdver 0.10\n\nobject O\n" + member + "\nend\n");
            return def;
        }

        public static void RunTestVarValueArray()
        {
            foreach (var m in new[] { "property varvalue[] p", "property varvalue[*] p", "property varvalue[3] p",
                                      "function varvalue[] f()", "function void f(varvalue[] a)" })
            {
                var defs = new Dictionary<string, ServiceDefinition> { { "example.varvaluearray", Parse(m) } };
                RRAssert.ThrowsException<ServiceDefinitionVerifyException>(
                    () => ServiceDefinitionUtil.VerifyServiceDefinitions(defs));
            }

            foreach (var m in new[] { "property varvalue p", "property varvalue{list} p", "property varvalue{int32} p",
                                      "property varvalue{string} p", "function varvalue f(varvalue a)" })
            {
                var defs = new Dictionary<string, ServiceDefinition> { { "example.varvaluearray", Parse(m) } };
                ServiceDefinitionUtil.VerifyServiceDefinitions(defs);
            }
            Console.WriteLine("RobDefVarValueArrayTest.RunTestVarValueArray passed");
        }
    }
}
