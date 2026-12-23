using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: VerifyModifier looked for a name anywhere in each modifier parameter, so hex and exponent
    // numbers ("0x1F" contains "x1F", "2.5e3" contains "e3") were looked up as constants and gave a spurious
    // "Could not verify modifier parameters" warning. Core matches the whole parameter
    // cSpell: ignore modparamname
    public static class RobDefModifierParamNameTest
    {
        static bool Warns(string member)
        {
            var parse_warnings = new List<Exception>();
            var def = new ServiceDefinition();
            def.FromString("service example.modparamname\n\nstdver 0.10\n\nobject O\nconstant int32 C 1\n" + member + "\nend\n", ref parse_warnings);
            var warnings = new List<Exception>();
            ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } }, ref warnings);
            return warnings.Any(w => w.Message.Contains("Could not verify modifier parameters"));
        }

        public static void RunTestModifierParamName()
        {
            RRAssert.IsFalse(Warns("property double p [x(1, 25, C)]"));
            RRAssert.IsFalse(Warns("property double p [x(0x1F)]"));
            RRAssert.IsFalse(Warns("property double p [x(-2.5e3, C)]"));
            RRAssert.IsTrue(Warns("property double p [x(1, D)]"));
            Console.WriteLine("RobDefModifierParamNameTest.RunTestModifierParamName passed");
        }
    }
}
