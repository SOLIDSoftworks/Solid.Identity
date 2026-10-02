// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "<Pending>", Scope = "member", Target = "~P:Solid.IdentityModel.Protocols.WsTrust.ProtectedKey.Secret")]
[assembly: SuppressMessage("Usage", "CA2211:Non-constant fields should not be visible", Justification = "Type has no properties", Scope = "member", Target = "~F:Solid.IdentityModel.Protocols.WsTrust.WsTrustVersion.TrustFeb2005")]
[assembly: SuppressMessage("Usage", "CA2211:Non-constant fields should not be visible", Justification = "Type has no properties", Scope = "member", Target = "~F:Solid.IdentityModel.Protocols.WsTrust.WsTrustVersion.Trust14")]
[assembly: SuppressMessage("Usage", "CA2211:Non-constant fields should not be visible", Justification = "Type has no properties", Scope = "member", Target = "~F:Solid.IdentityModel.Protocols.WsTrust.WsTrustVersion.Trust13")]
[assembly: SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Copy of array is returned", Scope = "member", Target = "~P:Solid.IdentityModel.Protocols.WsTrust.BinaryExchange.BinaryData")]
[assembly: SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Copy of array is returned", Scope = "member", Target = "~P:Solid.IdentityModel.Protocols.WsTrust.BinarySecret.Data")]
[assembly: SuppressMessage("Design", "CA1724:Properties should not return arrays", Justification = "Copy of array is returned", Scope = "member", Target = "~P:Solid.IdentityModel.Protocols.WsTrust.BinarySecret.Data")]
[assembly: SuppressMessage("Microsoft.Naming", "CA1724:TypeNamesShouldNotMatchNamespaces", Justification = "Using same name as in spec", Scope = "type", Target = "~T:Solid.IdentityModel.Protocols.WsTrust.Lifetime")]
[assembly: SuppressMessage("Microsoft.Naming", "CA1724:TypeNamesShouldNotMatchNamespaces", Justification = "Using same name as in spec", Scope = "type", Target = "~T:Solid.IdentityModel.Protocols.WsTrust.Claims")]
[assembly: SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms", Justification = "<Pending>", Scope = "member", Target = "~M:Solid.IdentityModel.Protocols.WsTrust.Psha1KeyGenerator.ComputeCombinedKey(System.Byte[],System.Byte[],System.Int32)~System.Byte[]")]
[assembly: SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms", Justification = "<Pending>", Scope = "member", Target = "~M:Solid.IdentityModel.Protocols.WsTrust.PshaDerivedKeyGenerator.PshaKeyGenerator.GetDerivedKey(System.String,System.Int32,System.Int32)~System.Byte[]")]
[assembly: SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "<Pending>", Scope = "member", Target = "~M:Solid.IdentityModel.Protocols.WsTrust.WsTrustSerializer.TryWriteSourceData(System.Xml.XmlDictionaryWriter,System.Object,System.Type)~System.Boolean")]
