using HL.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HL.Tests.EditMode.Project
{
    /// <summary>
    /// Regression for the integration bug where the Kenney avatar kept a stale T-pose skeleton: humanScale was 74.7
    /// instead of ~0.75, every humanoid pose threw the hips ~55 m up and the residents vanished from view.
    /// Run after <c>ProjectBuilder.BuildAll</c>.
    /// </summary>
    [TestFixture]
    [Category("Project")]
    public sealed class ResidentAvatarTests
    {
        private const string ResidentPrefab = GeneratedPaths.ResidentsDir + "/Characters/Resident_0.prefab";

        [Test]
        public void ResidentPrefabHasHumanSizedAvatarAndPose()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ResidentPrefab);
            Assert.IsNotNull(prefab, ResidentPrefab + " is missing; run BuildAll");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = instance.GetComponentInChildren<Animator>();
                Assert.IsNotNull(animator, "resident prefab has no Animator");
                Assert.IsTrue(animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman, "resident avatar is not a valid humanoid");
                animator.Rebind();
                Assert.That(animator.humanScale, Is.InRange(0.3f, 1.5f), "avatar human scale (hips height in metres)");

                animator.Update(0.5f);
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                Assert.IsNotNull(head, "no Head bone");
                Assert.That(head.position.y, Is.InRange(0.8f, 2.3f), "head height above the resident's feet after one animator update");
                var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr, "no SkinnedMeshRenderer");
                Assert.That(smr.bounds.size.y, Is.InRange(0.8f, 3f), "skinned body bounds height");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
