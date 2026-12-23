using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test (Core CORE-V140-24): VerifyModifiers compiled a regex and matched it against every object
    // option for each "unreliable" modifier of a pipe, warning once per match, so N repeated modifiers and N legacy
    // "option pipe <name> unreliable" lines gave N^2 warnings. The options are now checked for the first one only
    // cSpell: ignore unrelwarn
    public static class RobDefUnreliableWarningsTest
    {
        public static void RunTestUnreliableWarnings()
        {
            int n = 300;
            var sb = new StringBuilder("service example.unrelwarn\n\nobject O\n");
            for (int i = 0; i < n; i++) sb.Append("option pipe p unreliable\n");
            sb.Append("pipe double p [").Append(string.Join(",", Enumerable.Repeat("unreliable", n))).Append("]\nend\n");
            var parse_warnings = new List<Exception>();
            var def = new ServiceDefinition();
            def.FromString(sb.ToString(), ref parse_warnings);
            var warnings = new List<Exception>();
            ServiceDefinitionUtil.VerifyServiceDefinitions(new Dictionary<string, ServiceDefinition> { { def.Name, def } }, ref warnings);
            int c = warnings.Count(x => x.Message.Contains("Invalid member modifier combination: [unreliable]"));
            Console.WriteLine("RobDefUnreliableWarningsTest: {0} unreliable warnings", c);
            // n options matched once, and n - 1 repeated modifiers
            RRAssert.AreEqual(c, 2 * n - 1);
            Console.WriteLine("RobDefUnreliableWarningsTest.RunTestUnreliableWarnings passed");
        }
    }
}
