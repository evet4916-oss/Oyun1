using System.Collections.Generic;
using UnityEngine;

namespace Mekanik3D
{
    public class ProceduralGearScene : MonoBehaviour
    {
        private class GearItem
        {
            public Transform transform;
            public float speedDegPerSec;
        }

        private readonly List<GearItem> _gears = new List<GearItem>();
        private ParticleSystem _dustParticles;
        private Transform _assemblyRoot;
        private Camera _cam;

        public bool IsPaused { get; set; }
        public bool IsGameplayView { get; set; }
        public float AverageRpm { get; private set; }

        private Vector3 _menuCamPos = new Vector3(-0.6f, 0.0f, -10.5f);
        private Vector3 _gameCamPos = new Vector3(1.8f, 0.2f, -8.2f);
        private Quaternion _menuCamRot = Quaternion.Euler(2f, 5f, 0f);
        private Quaternion _gameCamRot = Quaternion.Euler(6f, -6f, 0f);
        private float _elapsed;

        public void Initialize(Camera targetCamera)
        {
            _cam = targetCamera;
            if (_cam != null)
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.052f, 0.066f, 0.090f, 1f);
                _cam.nearClipPlane = 0.25f;
                _cam.farClipPlane = 120f;
                _cam.transform.position = _menuCamPos;
                _cam.transform.rotation = _menuCamRot;
            }

            SetupLighting();
            BuildGearAssembly();
            BuildWorkshopParticles();
        }

        public void SetParticlesEnabled(bool enabled)
        {
            if (_dustParticles == null) return;
            var emission = _dustParticles.emission;
            emission.enabled = enabled;
            if (!enabled) _dustParticles.Clear();
            else if (!_dustParticles.isPlaying) _dustParticles.Play();
        }

        private void SetupLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.21f, 0.26f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.052f, 0.066f, 0.090f, 1f);
            RenderSettings.fogDensity = 0.032f;

            // Key light (warm amber industrial)
            GameObject keyObj = new GameObject("KeyLight_Warm");
            keyObj.transform.SetParent(transform, false);
            keyObj.transform.rotation = Quaternion.Euler(32f, -35f, 0f);
            Light key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.0f, 0.86f, 0.65f, 1f);
            key.intensity = 1.45f;

            // Rim light (cool steel blue)
            GameObject rimObj = new GameObject("RimLight_Cool");
            rimObj.transform.SetParent(transform, false);
            rimObj.transform.position = new Vector3(8.5f, 4.5f, -4.0f);
            Light rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.38f, 0.68f, 1.0f, 1f);
            rim.range = 28f;
            rim.intensity = 2.6f;

            // Back warm glow
            GameObject glowObj = new GameObject("BackGlow_Amber");
            glowObj.transform.SetParent(transform, false);
            glowObj.transform.position = new Vector3(1.5f, -3.2f, 5.5f);
            Light glow = glowObj.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1.0f, 0.56f, 0.14f, 1f);
            glow.range = 22f;
            glow.intensity = 2.2f;
        }

        private Material CreateMetalMaterial(Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Diffuse");

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private void BuildGearAssembly()
        {
            _assemblyRoot = new GameObject("GearAssembly").transform;
            _assemblyRoot.SetParent(transform, false);
            _assemblyRoot.position = new Vector3(2.8f, -0.2f, 2.2f);
            _assemblyRoot.rotation = Quaternion.Euler(8f, -18f, 0f);

            Material brassMat = CreateMetalMaterial(new Color(0.84f, 0.62f, 0.24f), 0.88f, 0.62f);
            Material steelMat = CreateMetalMaterial(new Color(0.36f, 0.42f, 0.50f), 0.85f, 0.56f);
            Material copperMat = CreateMetalMaterial(new Color(0.76f, 0.44f, 0.24f), 0.82f, 0.58f);
            Material darkIronMat = CreateMetalMaterial(new Color(0.18f, 0.21f, 0.26f), 0.72f, 0.38f);

            float module = 0.24f;
            float baseSpeed = 24f; // deg/sec

            // Primary main brass gear (24 teeth -> pitchR = 2.88)
            int zA = 24;
            float rA = zA * module * 0.5f;
            Vector3 posA = new Vector3(0f, 0f, 0f);
            AddGear("Gear_MainBrass", zA, module, 0.62f, 0.72f, posA, 0f, baseSpeed, brassMat, darkIronMat);

            // Meshing steel gear (16 teeth -> pitchR = 1.92)
            int zB = 16;
            float rB = zB * module * 0.5f;
            float angleAB = 32f * Mathf.Deg2Rad;
            Vector3 posB = posA + new Vector3(Mathf.Cos(angleAB), Mathf.Sin(angleAB), 0f) * (rA + rB);
            float speedB = -baseSpeed * ((float)zA / zB);
            float stepB = 360f / zB;
            float angleABDeg = angleAB * Mathf.Rad2Deg;
            float phaseB = (angleABDeg + 180f) + angleABDeg * ((float)zA / zB) - 0.32f * stepB;
            AddGear("Gear_DriveSteel", zB, module, 0.58f, 0.48f, posB, phaseB, speedB, steelMat, brassMat);

            // Secondary copper idler gear (12 teeth -> pitchR = 1.44)
            int zC = 12;
            float rC = zC * module * 0.5f;
            float angleAC = -132f * Mathf.Deg2Rad;
            Vector3 posC = posA + new Vector3(Mathf.Cos(angleAC), Mathf.Sin(angleAC), 0f) * (rA + rC);
            float speedC = -baseSpeed * ((float)zA / zC);
            float stepC = 360f / zC;
            float angleACDeg = angleAC * Mathf.Rad2Deg;
            float phaseC = (angleACDeg + 180f) + angleACDeg * ((float)zA / zC) - 0.32f * stepC;
            AddGear("Gear_IdlerCopper", zC, module, 0.54f, 0.36f, posC, phaseC, speedC, copperMat, steelMat);

            // Background large dark flywheel gear for depth
            AddGear("Gear_BackIron", 34, 0.28f, 0.70f, 1.35f, new Vector3(-2.6f, 2.4f, 2.6f), 0f, -8.5f, darkIronMat, brassMat);
            AddGear("Gear_BackSteel", 18, 0.22f, 0.46f, 0.52f, new Vector3(5.6f, -2.5f, 3.4f), 10f, 14f, steelMat, darkIronMat);

            AverageRpm = Mathf.Abs(baseSpeed) / 360f * 60f;
        }

        private void AddGear(string gearName, int teeth, float module, float thickness, float boreRadius,
            Vector3 localPos, float initialAngleDeg, float speedDegPerSec, Material bodyMat, Material hubMat)
        {
            GameObject go = new GameObject(gearName);
            go.transform.SetParent(_assemblyRoot, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, initialAngleDeg);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = CreateGearMesh(teeth, module, thickness, boreRadius);

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bodyMat;

            // Central metallic hub sleeve
            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            Destroy(hub.GetComponent<Collider>());
            hub.transform.SetParent(go.transform, false);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float hubDiam = boreRadius * 1.48f;
            hub.transform.localScale = new Vector3(hubDiam, thickness * 0.65f, hubDiam);
            hub.GetComponent<MeshRenderer>().sharedMaterial = hubMat;

            // Bolt ring decoration
            int boltCount = Mathf.Clamp(teeth / 4, 4, 8);
            float pitchR = teeth * module * 0.5f;
            float boltRingR = Mathf.Lerp(boreRadius, pitchR - module * 1.4f, 0.5f);
            if (boltRingR > boreRadius + 0.2f)
            {
                for (int i = 0; i < boltCount; i++)
                {
                    float a = (float)i / boltCount * Mathf.PI * 2f;
                    GameObject bolt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    bolt.name = "Bolt_" + i;
                    Destroy(bolt.GetComponent<Collider>());
                    bolt.transform.SetParent(go.transform, false);
                    bolt.transform.localPosition = new Vector3(Mathf.Cos(a) * boltRingR, Mathf.Sin(a) * boltRingR, -thickness * 0.45f);
                    bolt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    float bd = Mathf.Clamp(module * 0.72f, 0.12f, 0.24f);
                    bolt.transform.localScale = new Vector3(bd, 0.14f, bd);
                    bolt.GetComponent<MeshRenderer>().sharedMaterial = hubMat;
                }
            }

            _gears.Add(new GearItem { transform = go.transform, speedDegPerSec = speedDegPerSec });
        }

        private Mesh CreateGearMesh(int teeth, float module, float thickness, float boreRadius)
        {
            float pitchR = teeth * module * 0.5f;
            float addendum = module * 0.90f;
            float dedendum = module * 1.12f;
            float outerR = pitchR + addendum;
            float rootR = Mathf.Max(boreRadius + 0.16f, pitchR - dedendum);
            float halfT = thickness * 0.5f;

            // 4 points per tooth profile (trapezoidal involute approximation)
            List<Vector2> outerProfile = new List<Vector2>(teeth * 4);
            List<Vector2> innerProfile = new List<Vector2>(teeth * 4);

            float step = Mathf.PI * 2f / teeth;
            for (int i = 0; i < teeth; i++)
            {
                float a0 = i * step;
                float a1 = a0 + step * 0.19f;
                float a2 = a0 + step * 0.30f;
                float a3 = a0 + step * 0.52f;
                float a4 = a0 + step * 0.63f;

                float[] angles = { a1, a2, a3, a4 };
                float[] radii = { rootR, outerR, outerR, rootR };

                for (int k = 0; k < 4; k++)
                {
                    float ang = angles[k];
                    float rad = radii[k];
                    outerProfile.Add(new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad));
                    innerProfile.Add(new Vector2(Mathf.Cos(ang) * boreRadius, Mathf.Sin(ang) * boreRadius));
                }
            }

            int count = outerProfile.Count;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            // Helper to emit flat-shaded triangle
            void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int idx = verts.Count;
                verts.Add(a);
                verts.Add(b);
                verts.Add(c);
                tris.Add(idx);
                tris.Add(idx + 1);
                tris.Add(idx + 2);
            }

            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;

                Vector3 i0F = new Vector3(innerProfile[i].x, innerProfile[i].y, -halfT);
                Vector3 i1F = new Vector3(innerProfile[next].x, innerProfile[next].y, -halfT);
                Vector3 o0F = new Vector3(outerProfile[i].x, outerProfile[i].y, -halfT);
                Vector3 o1F = new Vector3(outerProfile[next].x, outerProfile[next].y, -halfT);

                Vector3 i0B = new Vector3(innerProfile[i].x, innerProfile[i].y, halfT);
                Vector3 i1B = new Vector3(innerProfile[next].x, innerProfile[next].y, halfT);
                Vector3 o0B = new Vector3(outerProfile[i].x, outerProfile[i].y, halfT);
                Vector3 o1B = new Vector3(outerProfile[next].x, outerProfile[next].y, halfT);

                // Front face (facing -Z toward camera)
                AddTri(i0F, o1F, o0F);
                AddTri(i0F, i1F, o1F);

                // Back face (facing +Z away from camera)
                AddTri(i0B, o0B, o1B);
                AddTri(i0B, o1B, i1B);

                // Outer tooth rim (outward normal)
                AddTri(o0F, o1B, o0B);
                AddTri(o0F, o1F, o1B);

                // Inner bore wall (inward normal)
                AddTri(i0F, i0B, i1B);
                AddTri(i0F, i1B, i1F);
            }

            Mesh mesh = new Mesh();
            mesh.name = "ProceduralGear_" + teeth;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildWorkshopParticles()
        {
            GameObject pObj = new GameObject("AmbientDustParticles");
            pObj.transform.SetParent(transform, false);
            pObj.transform.position = new Vector3(1.5f, 0f, 3.0f);

            _dustParticles = pObj.AddComponent<ParticleSystem>();
            var main = _dustParticles.main;
            main.loop = true;
            main.startLifetime = 8.0f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = new Color(1.0f, 0.72f, 0.30f, 0.48f);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _dustParticles.emission;
            emission.rateOverTime = 12f;

            var shape = _dustParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 11f, 8f);

            var colorOverLife = _dustParticles.colorOverLifetime;
            colorOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.76f, 0.35f), 0f), new GradientColorKey(new Color(0.95f, 0.55f, 0.2f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.3f), new GradientAlphaKey(0.55f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLife.color = grad;

            var renderer = pObj.GetComponent<ParticleSystemRenderer>();
            Shader pShader = Shader.Find("Particles/Standard Unlit");
            if (pShader == null) pShader = Shader.Find("Sprites/Default");
            if (pShader != null)
            {
                Material pMat = new Material(pShader);
                pMat.color = new Color(1f, 0.76f, 0.35f, 0.75f);
                renderer.sharedMaterial = pMat;
            }
        }

        private void Update()
        {
            if (!IsPaused)
            {
                float dt = Time.deltaTime;
                _elapsed += dt;

                for (int i = 0; i < _gears.Count; i++)
                {
                    _gears[i].transform.Rotate(0f, 0f, _gears[i].speedDegPerSec * dt, Space.Self);
                }

                if (_assemblyRoot != null)
                {
                    float swayY = IsGameplayView ? Mathf.Sin(_elapsed * 0.28f) * 8f - 12f : Mathf.Sin(_elapsed * 0.18f) * 5f - 18f;
                    float swayX = IsGameplayView ? Mathf.Cos(_elapsed * 0.22f) * 4f + 5f : Mathf.Cos(_elapsed * 0.16f) * 2f + 8f;
                    _assemblyRoot.rotation = Quaternion.Slerp(_assemblyRoot.rotation, Quaternion.Euler(swayX, swayY, 0f), Time.deltaTime * 2.5f);
                }
            }

            if (_cam != null)
            {
                Vector3 targetPos = IsGameplayView ? _gameCamPos : _menuCamPos;
                Quaternion targetRot = IsGameplayView ? _gameCamRot : _menuCamRot;
                _cam.transform.position = Vector3.Lerp(_cam.transform.position, targetPos, Time.unscaledDeltaTime * 3.2f);
                _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, targetRot, Time.unscaledDeltaTime * 3.2f);
            }
        }
    }
}
