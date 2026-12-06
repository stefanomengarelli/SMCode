/*  ===========================================================================
 *  
 *  File:       SMMacros.cs
 *  Version:    2.5.0
 *  Date:       December 2026
 *  Author:     Stefano Mengarelli  
 *  E-mail:     info@stefanomengarelli.it
 *  
 *  Copyright (C) 2010-2026 by Stefano Mengarelli - All rights reserved - Use, 
 *  permission and restrictions under license.
 *
 *  Macros management class. 
 *
 *  ===========================================================================
 */

using System.Text;

namespace SMCodeSystem
{

    /* */

    /// <summary>Macros management class.</summary>
    public class SMMacros
    {

        /* */

        #region Declarations

        /*  ===================================================================
         *  Declarations
         *  ===================================================================
         */

        /// <summary>SM session instance.</summary>
        private readonly SMCode SM = null;

        /// <summary>Items collection.</summary>
        private SMDictionary items = null;

        #endregion

        /* */

        #region Properties

        /*  ===================================================================
         *  Properties
         *  ===================================================================
         */

        /// <summary>Quick access declaration.</summary>
        public string this[string _Macro]
        {
            get { return items.Get(_Macro); }
            set { items.Set(_Macro, value); }
        }

        /// <summary>Quick access declaration.</summary>
        public string this[int _Index]
        {
            get { return items[_Index].Value; }
            set { items[_Index].Value = value; }
        }

        /// <summary>Return items count.</summary>
        public int Count { get { return items.Count; } }

        /// <summary>Get or set macro date format.</summary>
        public string DateFormat { get; set; } = "yyyy-MM-dd";

        /// <summary>Get or set macro field prefix.</summary>
        public string FieldPrefix { get; set; } = "";

        /// <summary>Get or set macro field suffix.</summary>
        public string FieldSuffix { get; set; } = "";

        /// <summary>Get or set macro max length (default 64).</summary>
        public int MaxLength { get; set; } = 64;

        /// <summary>Get or set macro prefix (default %%).</summary>
        public string Prefix { get; set; } = "%%";

        /// <summary>Get or set macro suffix (default %%).</summary>
        public string Suffix { get; set; } = "%%";

        #endregion

        /* */

        #region Initialization

        /*  ===================================================================
         *  Initialization
         *  ===================================================================
         */

        /// <summary>Class constructor.</summary>
        public SMMacros(SMCode _SM = null)
        {
            SM = SMCode.CurrentOrNew(_SM);
            InitializeInstance();
        }

        /// <summary>Class constructor.</summary>
        public SMMacros(SMMacros _OtherInstance, SMCode _SM = null)
        {
            if (_SM==null) _SM = _OtherInstance.SM;
            SM = SMCode.CurrentOrNew(_SM);
            InitializeInstance();
            Assign(_OtherInstance);
        }

        /// <summary>Initialize instance.</summary>
        public void InitializeInstance()
        {
            items = new SMDictionary(SM);
            items.Sorted = true;
            items.IgnoreCase = true;
        }

        #endregion

        /* */

        #region Methods

        /*  ===================================================================
         *  Methods
         *  ===================================================================
         */

        /// <summary>Assign instance properties from another.</summary>
        public void Assign(SMMacros _OtherInstance)
        {
            int i;
            Clear();
            for (i = 0; i < _OtherInstance.items.Count; i++)
            {
                items.Add(_OtherInstance.items[i]);
            }
        }

        /// <summary>Clear item.</summary>
        public void Clear()
        {
            items.Clear();
        }

        /// <summary>Find first user with passed username.
        /// Return item index or -1 if not found.</summary>
        public int Find(string _Macro)
        {
            return items.Find(_Macro);
        }

        /// <summary>Return next macro position in value and related macro name, or -1 if not found.</summary>
        public int Find(string _Value, ref string _Macro, int _Start = 0)
        {
            int r = -1, l, j;
            _Macro = "";
            if ((_Value != null) && (Prefix != null) && (Suffix != null) && (_Start > -1))
            {
                if ((_Value.Length > 0) && (Prefix.Length > 0) && (Suffix.Length > 0) && (_Start < _Value.Length))
                {
                    r = _Value.IndexOf(Prefix, _Start);
                    if (r > -1)
                    {
                        j = _Value.IndexOf(Suffix, r + Prefix.Length);
                        if (j > -1)
                        {
                            l = j - r - Prefix.Length;
                            if ((l > 0) && (l <= MaxLength))
                            {
                                _Macro = _Value.Substring(r + Prefix.Length, l);
                                if (_Macro.IndexOf(' ') > -1) _Macro = "";
                            }
                            if (_Macro.Length < 1) r = Find(_Value, ref _Macro, j);
                        }
                        else r = -1;
                    }
                }
            }
            return r;
        }

        /// <summary>Return true if value contains macros, false otherwise.</summary>
        public bool Has(string _Value)
        {
            string macro = "";
            return Find(_Value, ref macro) > -1;
        }

        /// <summary>Add user item and sort collection.</summary>
        public int Set(string _Macro, string _Value, object _Tag = null)
        {
            return items.Set(_Macro, _Value, _Tag);
        }

        /// <summary>Add user item and sort collection.</summary>
        public string Get(string _Macro)
        {
            return items.Get(_Macro);
        }

        /// <summary>Add user item and sort collection.</summary>
        public object GetTag(string _Macro)
        {
            return items.GetTag(_Macro);
        }

        /// <summary>Replace value index macros with related values (eg. %%0%%, %%1%%).</summary>
        public string ParseMacro(string _Value, string[] _Values)
        {
            int i = 0;
            if (_Value != null)
            {
                if ((_Values != null) && (_Value.Length > MacroPrefix.Length))
                {
                    if (_Value.IndexOf(MacroPrefix) > -1)
                    {
                        while (i < _Values.Length)
                        {
                            _Value = Replace(_Value, MacroPrefix + i.ToString() + MacroSuffix, _Values[i], MacroIgnoreCase);
                            i++;
                        }
                    }
                }
                return _Value;
            }
            else return "";
        }

        /// <summary>Return value with macros replacement.</summary>
        public string Parse(string _Value, SMDictionary _Macros = null, SMDataset _Dataset = null, string[] _Values = null, bool _IncludeBlobMacros = false)
        {
            int i, j, p = 0;
            string macro = "";
            StringBuilder r = new StringBuilder();
            // parse value with macros
            i = 0;
            while (i > -1)
            {
                i = FindMacro(_Value, ref macro, p);
                if ((i > -1) && (p < _Value.Length))
                {
                    r.Append(_Value, p, i - p);
                    if ((macro.Length > 0)
                        && (macro.Length <= MacroMaxLength)
                        && (macro.IndexOf(' ') < 0)
                        && (macro.IndexOf('\t') < 0)
                        && (macro.IndexOf('\n') < 0)
                        && (macro.IndexOf('\r') < 0)
                        )
                    {
                        if ((_Values != null) && IsDigits(macro))
                        {
                            j = ToInt(macro, -1);
                            if ((j > -1) && (j < _Values.Length)) r.Append(_Values[j]);
                            else r.Append(_Macros.Get(macro));
                        }
                        else r.Append(_Macros.Get(macro));
                        p = i + MacroPrefix.Length + macro.Length + MacroSuffix.Length;
                    }
                    else
                    {
                        r.Append(_Value, i, MacroPrefix.Length);
                        p = i + MacroPrefix.Length;
                    }
                }
                else r.Append(_Value, p, _Value.Length - p);
            }
            // return value
            return r.ToString();
        }

        #endregion

        /* */

    }

    /* */

}
