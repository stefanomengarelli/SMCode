/*  ===========================================================================
 *  
 *  File:       SMMacros.cs
 *  Version:    2.5.1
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

using System;
using System.Runtime.InteropServices;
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

        /// <summary>Return macros dictionary.</summary>
        public SMDictionary Dictionary { get { return items; } }

        /// <summary>Get or set macro field prefix.</summary>
        public string FieldPrefix { get; set; } = "";

        /// <summary>Get or set macro field suffix.</summary>
        public string FieldSuffix { get; set; } = "";

        /// <summary>Get or set ignore case flag.</summary>
        public bool IgnoreCase 
        {
            get { return items.IgnoreCase; }
            set { items.IgnoreCase = value; }
        }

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
        public SMMacros(SMCode _SM = null, bool _IncludeSystemMacros = true, SMMacros _Macros = null, string[] _Values = null, SMDataset _Dataset = null, bool _IncludeBlobMacros = false)
        {
            SM = SMCode.CurrentOrNew(_SM);
            InitializeInstance();
            if (_IncludeSystemMacros) Set().Set(SM.User);
            if (_Macros != null) Set(_Macros);
            if (_Values != null) Set(_Values);
            if (_Dataset != null) Set(_Dataset.Database).Set(_Dataset, _IncludeBlobMacros);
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
        public SMMacros Assign(SMMacros _OtherInstance)
        {
            int i;
            Clear();
            for (i = 0; i < _OtherInstance.items.Count; i++)
            {
                items.Add(_OtherInstance.items[i]);
            }
            return this;
        }

        /// <summary>Clear item.</summary>
        public SMMacros Clear()
        {
            items.Clear();
            return this;
        }

        /// <summary>Extract macros from value and remove them from collection.</summary>
        public SMMacros Extract(string _Values)
        {
            int i = 0;
            string macro = "?";
            while (macro.Length > 0)
            {
                i = Find(_Values, ref macro, i);
                if ((i > -1) && Validate(macro))
                {
                    if (Find(macro) < 0) items.Add(macro, "");
                }
                i += Prefix.Length + macro.Length + Suffix.Length;
            }
            return this;
        }

        /// <summary>Return macro string related to field value of current active record.</summary>
        public string Field(SMDataset _Dataset, string _FieldName)
        {
            if (_Dataset == null) return "";
            else return Field(_Dataset, _Dataset.ColumnIndex(_FieldName));
        }

        /// <summary>Return macro string related to field value of current active record.</summary>
        public string Field(SMDataset _Dataset, int _ColumnIndex, bool _IncludeBlobMacros = true)
        {
            Type ty;
            if ((_Dataset != null) && (_ColumnIndex > -1) && (_ColumnIndex < _Dataset.Columns.Count))
            {
                if (_Dataset.DataReady())
                {
                    ty = _Dataset.Columns[_ColumnIndex].DataType;
                    if (SMDataType.IsText(ty)) return _Dataset.FieldStr(_ColumnIndex);
                    else if (SMDataType.IsInteger(ty)) return _Dataset.FieldInt(_ColumnIndex).ToString();
                    else if (SMDataType.IsNumeric(ty)) return _Dataset.FieldDouble(_ColumnIndex).ToString("###############0.############");
                    else if (SMDataType.IsDate(ty)) return SM.ToStr(_Dataset.FieldDateTime(_ColumnIndex), DateFormat);
                    else if (SMDataType.IsBoolean(ty)) return SM.ToBool(_Dataset.FieldBool(_ColumnIndex));
                    else if (_IncludeBlobMacros && SMDataType.IsBlob(ty)) return SM.Base64EncodeBytes(_Dataset.FieldBlob(_ColumnIndex));
                    else return _Dataset.FieldStr(_ColumnIndex);
                }
                else return "";
            }
            else return "";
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

        /// <summary>Return true if value contains macros, false otherwise.</summary>
        public bool Has(string _Value)
        {
            string macro = "";
            return Find(_Value, ref macro) > -1;
        }

        /// <summary>Add system macros to collection.</summary>
        public SMMacros Set()
        {
            DateTime now = DateTime.Now;
            Set("applpath", SM.FixPath(SM.ApplicationPath));
            Set("commpath", SM.FixPath(SM.CommonPath));
            Set("datapath", SM.FixPath(SM.DataPath));
            Set("date", SM.ToStr(now, false));
            Set("deskpath", SM.FixPath(SM.DesktopPath));
            Set("docspath", SM.FixPath(SM.DocumentsPath));
            Set("execname", SM.FixPath(SM.ExecutableName));
            Set("execpath", SM.FixPath(SM.ExecutablePath));
            Set("machine", SM.Machine());
            Set("mydocspath", SM.FixPath(SM.UserDocumentsPath));
            Set("temppath", SM.FixPath(SM.TempPath));
            Set("time", now.ToString("HH:mm:ss"));
            Set("sysuser", SM.SystemUser());
            Set("version", SM.ExtractVersion(SM.Version, 4, -1));
            return this;
        }

        /// <summary>Add user macros to collection.</summary>
        public SMMacros Set(SMUser _User)
        {
            if (_User == null) _User = SM.User;
            else _User = new SMUser(SM);
            Set("user", _User.UserName);
            Set("userid", _User.IdUser.ToString());
            Set("userfirstname", _User.FirstName);
            Set("userlastname", _User.LastName);
            Set("userbirthdate", SM.ToStr(_User.BirthDate, false));
            Set("usersex", "" + _User.Sex);
            Set("usertaxcode", _User.TaxCode);
            Set("usertext", _User.Text);
            return this;
        }

        /// <summary>Add user item and sort collection.</summary>
        public SMMacros Set(string _Macro, string _Value, object _Tag = null)
        {
            items.Set(_Macro, _Value, _Tag);
            return this;
        }

        /// <summary>Add database macros to collection.</summary>
        public SMMacros Set(SMDatabase _Database)
        {
            string ext;
            if (_Database != null)
            {
                Set("dbhost", _Database.Host);
                Set("database", _Database.Database);
                Set("dbpath", _Database.Path);
                Set("dbuser", _Database.User);
                Set("dbpassword", _Database.Password);
                ext = SM.FileExtension(_Database.Database).Trim();
                if (ext.Length < 1) ext = "mdb";
                Set("mdbpath", SM.Combine(_Database.Path, _Database.Database, ext));
                Set("dbtimeout", _Database.ConnectionTimeout.ToString());
                Set("dbcmdtout", _Database.CommandTimeout.ToString());
            }
            return this;
        }

        /// <summary>Add fields macros from dataset to collection.</summary>
        public SMMacros Set(SMDataset _Dataset, bool _IncludeBlobMacros = false, bool _IncludeRecordInfo = false)
        {
            int i;
            if (_Dataset != null)
            {
                for (i = 0; i < _Dataset.Columns.Count; i++)
                {
                    Set(_Dataset.Columns[i].ColumnName, Field(_Dataset, i, _IncludeBlobMacros));
                }
                if (_IncludeRecordInfo)
                {
                    Set("recordid", SM.Base64Encode(_Dataset.PrimaryKeyValue));
                    Set("recordindex", _Dataset.RecordIndex.ToString());
                    Set("recordnumber", (_Dataset.RecordIndex + 1).ToString());
                }
            }
            return this;
        }

        /// <summary>Merge macros from another instance.</summary>
        public SMMacros Set(SMMacros _Macros)
        {
            if (_Macros != null) items.Merge(_Macros.items);
            return this;
        }

        /// <summary>Merge macros from a dictionary.</summary>
        public SMMacros Set(SMDictionary _Dictionary)
        {
            if (_Dictionary != null) items.Merge(_Dictionary);
            return this;
        }

        /// <summary>Merge number indexed macros for values array or key-value pair if specified.</summary>
        public SMMacros Set(string[] _Values, bool _KeyValuesPair = false)
        {
            int i;
            if (_Values != null)
            {
                if (_KeyValuesPair)
                {
                    for (i = 0; i < _Values.Length - 1; i += 2)
                    {
                        if (i + 1 < _Values.Length) Set(_Values[i], _Values[i + 1]);
                    }
                }
                else
                {
                    for (i = 0; i < _Values.Length; i++)
                    {
                        Set(i.ToString(), _Values[i]);
                    }
                }
            }
            return this;
        }

        /// <summary>Merge parameters macros from a string.</summary>
        public SMMacros Set(string _Parameters)
        {
            items.FromParameters(_Parameters);
            return this;
        }

        /// <summary>Return value with macros replacement.</summary>
        public string Parse(string _Value, bool _IncludeSystemMacros = false, SMMacros _Macros = null, string[] _Values = null, SMDataset _Dataset = null, bool _IncludeBlobMacros = false)
        {
            int i, p = 0;
            string macro = "";
            StringBuilder r = new StringBuilder();
            // add parameters if not null
            if (_IncludeSystemMacros) Set().Set(SM.User);
            if (_Macros != null) Set(_Macros);
            if (_Values != null) Set(_Values);
            if (_Dataset != null) Set(_Dataset.Database).Set(_Dataset, _IncludeBlobMacros);
            // parse value with macros
            i = 0;
            while (i > -1)
            {
                i = Find(_Value, ref macro, p);
                if ((i > -1) && (p < _Value.Length))
                {
                    r.Append(_Value, p, i - p);
                    if (Validate(macro))
                    {
                        r.Append(Get(macro));
                        p = i + Prefix.Length + macro.Length + Suffix.Length;
                    }
                    else
                    {
                        r.Append(_Value, i, Prefix.Length);
                        p = i + Prefix.Length;
                    }
                }
                else r.Append(_Value, p, _Value.Length - p);
            }
            // return value
            return r.ToString();
        }

        /// <summary>Return true if macro is valid, false otherwise. Valid macro is not null,
        /// has length between 1 and MaxLength, and does not contain spaces or line breaks.</summary>
        public bool Validate(string _Macro)
        {
            if (_Macro == null) return false;
            else if ((_Macro.Length < 1) || (_Macro.Length > MaxLength)) return false;
            else if (_Macro.IndexOf(' ') > -1) return false;
            else if (_Macro.IndexOf('\t') > -1) return false;
            else if (_Macro.IndexOf('\n') > -1) return false;
            else if (_Macro.IndexOf('\r') > -1) return false;
            else return true;
        }

        #endregion

        /* */

    }

    /* */

}
