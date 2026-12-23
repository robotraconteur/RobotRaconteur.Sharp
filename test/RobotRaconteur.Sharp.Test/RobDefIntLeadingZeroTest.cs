using System;
using System.Collections.Generic;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: a decimal integer literal is 0 or starts with 1-9 (standard, Numeric Literals:
    // INT ::= [+-]? ('0' | POS_INT)), as in Core. Sharp's integer regex accepted any digits, so integer constants
    // and enum values with leading zeros (07, read as 7) were accepted
    // cSpell: ignore intleadingzero
    public static class RobDefIntLeadingZeroTest
    {
        static bool Accepted(string body)
        {
            try
            {
                var def = new ServiceDefinition();
                def.FromString("service example.intleadingzero\n\nstdver 0.10\n\n" + body);
                var defs = new Dictionary<string, ServiceDefinition> { { def.Name, def } };
                ServiceDefinitionUtil.VerifyServiceDefinitions(defs);
                return true;
            }
            catch (ServiceDefinitionParseException)
            {
                return false;
            }
            catch (ServiceDefinitionVerifyException)
            {
                return false;
            }
        }

        public static void RunTestIntLeadingZero()
        {
            foreach (var body in new[] { "constant int32 c 07\n", "constant int32 c -07\n", "constant int32 c +00\n",
                                         "constant uint8[] a {1, 007}\n", "enum E\na = 07,\nb\nend\n",
                                         "enum E\na = -01\nend\n" })
            {
                if (Accepted(body))
                {
                    Console.WriteLine("Accepted: {0}", body);
                }
                RRAssert.IsFalse(Accepted(body));
            }

            foreach (var body in new[] { "constant int32 c 0\n", "constant int32 c -0\n", "constant int32 c +10\n",
                                         "constant int32 c 0x07\n", "constant uint8[] a {0, 10, 0x0f}\n",
                                         "constant double d 0.5\n", "enum E\na = 0,\nb = 10,\nc = 0x07\nend\n" })
            {
                if (!Accepted(body))
                {
                    Console.WriteLine("Rejected: {0}", body);
                }
                RRAssert.IsTrue(Accepted(body));
            }
            Console.WriteLine("RobDefIntLeadingZeroTest.RunTestIntLeadingZero passed");
        }
    }
}
