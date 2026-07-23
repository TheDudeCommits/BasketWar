using System.Collections.Generic;
using BasketWar.Runtime.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BasketWar.Tests.RuntimeMechanics
{
    public sealed class InputBindingTests
    {
        private GameObject _inputObject;
        private BasketWarInputReader _reader;

        [SetUp]
        public void SetUp()
        {
            _inputObject = new GameObject("InputReaderTest");
            _inputObject.SetActive(false);
            _reader = _inputObject.AddComponent<BasketWarInputReader>();
            _reader.InitializeActions();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_inputObject);
        }

        [Test]
        public void Move_HasKeyboardAndGamepadBindings()
        {
            HashSet<string> paths = GetBindingPaths(_reader.MoveAction);

            Assert.That(paths, Does.Contain("<Keyboard>/w"));
            Assert.That(paths, Does.Contain("<Gamepad>/leftStick"));
        }

        [Test]
        public void Primary_HasMouseKeyboardAndGamepadBindings()
        {
            HashSet<string> paths = GetBindingPaths(_reader.PrimaryAction);

            Assert.That(paths, Does.Contain("<Mouse>/leftButton"));
            Assert.That(paths, Does.Contain("<Keyboard>/space"));
            Assert.That(paths, Does.Contain("<Gamepad>/rightTrigger"));
        }

        private static HashSet<string> GetBindingPaths(InputAction action)
        {
            HashSet<string> paths = new HashSet<string>();
            for (int index = 0; index < action.bindings.Count; index++)
            {
                if (!string.IsNullOrEmpty(action.bindings[index].path))
                {
                    paths.Add(action.bindings[index].path);
                }
            }

            return paths;
        }
    }
}
