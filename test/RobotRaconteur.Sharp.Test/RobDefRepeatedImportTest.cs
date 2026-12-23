using System;
using System.Collections.Generic;
using System.Linq;
using RobotRaconteurSharp;
using RobotRaconteurTest;

namespace RobotRaconteurSharp.Test
{
    // Regression test: VerifyServiceDefinitions added each import to a Dictionary with Add, so a service definition
    // that imports the same service twice threw ArgumentException. The released com.robotraconteur.signal robdef
    // imports com.robotraconteur.device twice. As Core, a repeated import is a warning
    // cSpell: ignore dupimport
    public static class RobDefRepeatedImportTest
    {
        public static void RunTestRepeatedImport()
        {
            var imported = new ServiceDefinition();
            imported.FromString("service example.imported\n\nstdver 0.10\n\nstruct A\nfield int32 a\nend\n");
            var def = new ServiceDefinition();
            def.FromString("service example.dupimport\n\nstdver 0.10\n\nimport example.imported\nimport example.imported\n\n"
                + "using example.imported.A\n\nstruct S\nfield A a\nend\n");
            var defs = new Dictionary<string, ServiceDefinition> { { imported.Name, imported }, { def.Name, def } };

            var warnings = new List<Exception>();
            ServiceDefinitionUtil.VerifyServiceDefinitions(defs, ref warnings);
            RRAssert.AreEqual(warnings.Count(x => x.Message.Contains("more than once")), 1);

            // A repeated import of a missing service definition is still an error
            var def2 = new ServiceDefinition();
            def2.FromString("service example.dupimport2\n\nstdver 0.10\n\nimport example.missing\nimport example.missing\n\n"
                + "struct S\nfield int32 a\nend\n");
            RRAssert.ThrowsException<ServiceDefinitionVerifyException>(() => ServiceDefinitionUtil.VerifyServiceDefinitions(
                new Dictionary<string, ServiceDefinition> { { def2.Name, def2 } }));
            Console.WriteLine("RobDefRepeatedImportTest.RunTestRepeatedImport passed");
        }
    }
}
