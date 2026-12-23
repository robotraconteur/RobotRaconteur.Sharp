using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: the member modifier regexes had no end anchor, and Regex.IsMatch/Match accept a prefix, so
    // once the parameter list did not match, the bare modifier name did and the modifier was accepted with its
    // parameters unchecked. Core matches the whole modifier (boost::regex_match), as the standard's grammar
    // modifier ::= NAME ('(' S? modifier_param (S? ',' S? modifier_param)* S? ')')?
    // cSpell: ignore modanchor
    public static class RobDefModifierEndAnchorTest
    {
        static ServiceDefinition Parse(string modifier)
        {
            var parse_warnings = new List<Exception>();
            var def = new ServiceDefinition();
            def.FromString("service example.modanchor\n\nstdver 0.10\n\nobject O\nconstant int32 C 1\nproperty double p [" +
                               modifier + "]\nend\n",
                           ref parse_warnings);
            return def;
        }

        static void Verify(ServiceDefinition def)
        {
            var warnings = new List<Exception>();
            ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } }, ref warnings);
        }

        public static void RunTestModifierEndAnchor()
        {
            string[] invalid = { "x(1 2)", "x()", "x( )", "x(1,)", "x(,1)", "x(+)", "x(1.2.3)", "x(0x)", "x(a b)", "x(C D)", "x(1,2 3)" };
            bool failed = false;
            foreach (var mod in invalid)
            {
                try
                {
                    Parse(mod);
                    Console.WriteLine("RobDefModifierEndAnchorTest: accepted invalid modifier [" + mod + "]");
                    failed = true;
                }
                catch (ServiceDefinitionParseException)
                { }
            }

            string[] valid = { "x", "x(1)", "x( 1 , C )", "x(-3, 2.5, 0x1F, C)", "x(1e3)", "x(.5,-0x2)" };
            foreach (var mod in valid)
            {
                try
                {
                    Verify(Parse(mod));
                }
                catch (Exception e)
                {
                    Console.WriteLine("RobDefModifierEndAnchorTest: rejected valid modifier [" + mod + "]: " + e.Message);
                    failed = true;
                }
            }

            // VerifyModifier also checks the whole modifier, for definitions built in code
            foreach (var mod in invalid)
            {
                var def = Parse("x(1)");
                def.Objects["O"].Members["p"].Modifiers[0] = mod;
                try
                {
                    Verify(def);
                    Console.WriteLine("RobDefModifierEndAnchorTest: verified invalid modifier [" + mod + "]");
                    failed = true;
                }
                catch (ServiceDefinitionVerifyException)
                { }
            }

            RRAssert.IsFalse(failed);
            Console.WriteLine("RobDefModifierEndAnchorTest.RunTestModifierEndAnchor passed");
        }
    }
}
