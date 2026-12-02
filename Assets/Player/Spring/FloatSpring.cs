using UnityEngine;

/* Code obtained originally from: https://github.com/thammin/unity-spring.
 * Modified by Chris from LlamAcademy
MIT License

Copyright (c) 2019 Paul Young
Copyright (c) 2022 LlamAcademy

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
 */

namespace Player.Spring
{
    /// <summary>
    /// Closed-form damped harmonic oscillator spring.
    /// The spring keeps its previous velocity when its target changes.
    /// </summary>
    public class FloatSpring : BaseSpring<float>
    {
        private float _springTime;

        public override void Reset()
        {
            _springTime = 0f;
            CurrentValue = StartValue;
            CurrentVelocity = 0f;
            InitialVelocity = 0f;
        }

        public override void UpdateEndValue(float value, float velocity)
        {
            StartValue = CurrentValue;
            EndValue = value;
            InitialVelocity = velocity;
            _springTime = 0f;
        }

        public override float Evaluate(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f)
                return CurrentValue;

            var c = Mathf.Max(0f, Damping);
            var m = Mass;
            var k = Stiffness;

            // Invalid physical parameters would produce NaN/Infinity through sqrt/division.
            if (float.IsNaN(m) || float.IsInfinity(m) || m <= 0f ||
                float.IsNaN(k) || float.IsInfinity(k) || k <= 0f)
            {
                CurrentValue = EndValue;
                CurrentVelocity = 0f;
                return CurrentValue;
            }

            _springTime += deltaTime;

            var v0 = -InitialVelocity;
            var t = _springTime;
            var zeta = c / (2f * Mathf.Sqrt(k * m));
            var omega0 = Mathf.Sqrt(k / m);
            var x0 = EndValue - StartValue;
            var omegaZeta = omega0 * zeta;

            float x;
            float velocity;

            if (zeta < 1f)
            {
                var omega1 = omega0 * Mathf.Sqrt(1f - zeta * zeta);
                var exponential = Mathf.Exp(-omegaZeta * t);
                var coefficient = (v0 + omegaZeta * x0) / omega1;
                var cosine = Mathf.Cos(omega1 * t);
                var sine = Mathf.Sin(omega1 * t);

                x = exponential * (x0 * cosine + coefficient * sine);
                velocity = -exponential *
                    ((x0 * omegaZeta - coefficient * omega1) * cosine +
                     (x0 * omega1 + coefficient * omegaZeta) * sine);
            }
            else if (zeta > 1f)
            {
                var omega2 = omega0 * Mathf.Sqrt(zeta * zeta - 1f);
                var z1 = -omegaZeta - omega2;
                var z2 = -omegaZeta + omega2;
                var e1 = Mathf.Exp(z1 * t);
                var e2 = Mathf.Exp(z2 * t);
                var c1 = (v0 - x0 * z2) / (-2f * omega2);
                var c2 = x0 - c1;

                x = c1 * e1 + c2 * e2;
                velocity = c1 * z1 * e1 + c2 * z2 * e2;
            }
            else
            {
                var exponential = Mathf.Exp(-omega0 * t);
                x = exponential * (x0 + (v0 + omega0 * x0) * t);
                velocity = exponential *
                    (v0 * (1f - t * omega0) + t * x0 * (omega0 * omega0));
            }

            CurrentValue = EndValue - x;
            CurrentVelocity = velocity;
            return CurrentValue;
        }
    }
}