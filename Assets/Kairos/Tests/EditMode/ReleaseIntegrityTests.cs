using NUnit.Framework;
using UnityEditor;

namespace Kairos.Tests
{
    /// Pruebas de integridad de la versión v1.0: 3 sectores/buques, 5 compartimentos K1-K5,
    /// 7 escenas en Build Settings y estado limpio al iniciar una nueva partida.
    public class ReleaseIntegrityTests
    {
        [Test]
        public void HayTresSectoresConBuquesObjetivoDistintos()
        {
            Assert.AreEqual(3, CaseData.Sectors.Length);
            string s0 = CaseData.TargetFor(0).name;
            string s1 = CaseData.TargetFor(1).name;
            string s2 = CaseData.TargetFor(2).name;
            Assert.AreNotEqual(s0, s1);
            Assert.AreNotEqual(s1, s2);
            Assert.AreNotEqual(s0, s2);
        }

        [Test]
        public void CompartimentosK1aK5TienenUnUnicoCompartimentoConPersonas()
        {
            Assert.AreEqual(5, CaseData.Compartments.Length);
            int conPersonas = 0;
            foreach (var k in CaseData.Compartments)
                if (k.kind == 1) conPersonas++;
            Assert.AreEqual(1, conPersonas, "Debe haber exactamente un compartimento con personas (K4).");
        }

        [Test]
        public void BuildSettingsTieneLas7EscenasHabilitadasEmpezandoPorMenu()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(7, scenes.Length, "El proyecto debe registrar las 7 escenas oficiales.");
            Assert.IsTrue(scenes[0].enabled && scenes[0].path.EndsWith("00_Menu.unity"), "La escena 0 debe ser 00_Menu.unity.");
            foreach (var s in scenes)
                Assert.IsTrue(s.enabled, "Todas las escenas en Build Settings deben estar habilitadas: " + s.path);
        }

        [Test]
        public void PrefabDron3DYBarcosExistenEnProyecto()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kairos/Resources/Drone_3D.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kairos/Prefabs/HaiFeng77.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kairos/Prefabs/KestrelExplorer.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Kairos/Prefabs/OceanicCrown9.prefab"));
        }

        [Test]
        public void CadaBuqueTienePistasOriginalesDeSigiloYAlarma()
        {
            string[] tracks = {
                "Music/passages_haifeng", "Music/urgent_haifeng",
                "Music/passages_kestrel", "Music/urgent_kestrel",
                "Music/passages_crown",   "Music/urgent_crown",
                "Music/title", "Music/sector", "Music/underwater", "Music/victory"
            };
            foreach (var t in tracks)
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.AudioClip>(t), "Falta pista de música: " + t);
        }

        [Test]
        public void NuevaPartidaInicializaEstadoLimpioEnFase1()
        {
            var state = new CaseState();
            Assert.AreEqual(0, state.sector);
            Assert.AreEqual(1, state.phase);
            Assert.AreEqual(60, state.abLeft);
            Assert.AreEqual(0f, state.suspicion);
        }
    }
}
