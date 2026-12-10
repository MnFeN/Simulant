using Simulant.UI;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Simulant.Simulation.Options
{
    public class TextBoxOption : SimOption<string>
    {
        public TextBoxOption(string propName, string labelText, string defaultValue, string hint = null)
            : base(propName, labelText, defaultValue ?? string.Empty, hint)
        {
        }

        protected override Control CreateControl(OptionEditor editor)
        {
            var txt = new TextBoxEx
            {
                Text = _default,
            };
            editor.ApplyStyle(txt);
            return txt;
        }

        internal override string GetValue() => (Control as TextBox)?.Text ?? _default;
        protected override void SetValue(string value) => ((TextBox)Control).Text = value;
    }
}
