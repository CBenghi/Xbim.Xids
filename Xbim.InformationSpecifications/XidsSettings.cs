namespace Xbim.InformationSpecifications
{
	/// <summary>
	/// Controls how exact IFC class names in <see cref="IfcTypeFacet"/> are cased when loading a <see cref="Xids"/> model.
	/// </summary>
	public enum IfcTypeCaseMode
	{
		/// <summary>
		/// Preserve the casing as stored in the source file (e.g. UPPERCASE in buildingSMART IDS XML).
		/// </summary>
		Preserve,
		/// <summary>
		/// Normalize exact IFC class names to canonical CamelCase (e.g. <c>IfcWall</c>).
		/// </summary>
		CamelCase,
		/// <summary>
		/// Normalize exact IFC class names to UPPERCASE (e.g. <c>IFCWALL</c>).
		/// </summary>
		UpperCase
	}

	/// <summary>
	/// Options controlling how a <see cref="Xids"/> model is loaded.
	/// </summary>
	public class XidsLoadOptions
	{
		/// <summary>
		/// Controls how exact IFC class names in <see cref="IfcTypeFacet"/> are cased on load.
		/// Defaults to <see cref="XidsSettings.DefaultIfcTypeCase"/>.
		/// </summary>
		public IfcTypeCaseMode IfcTypeCase { get; set; } = Xids.Settings.DefaultIfcTypeCase;
	}

	/// <summary>
	/// Settings controlling system behaviour
	/// </summary>
	public class XidsSettings
	{
		/// <summary>
		/// Determines if the XML output should be indented for readability. (Default: true)
		/// </summary>
		public bool PrettyOutput { get; set; } = true;

		/// <summary>
		/// Determine the maximum number of values to output when describing a Facet. (Default: truncate at 10)
		/// </summary>
		/// <remarks>Can be used to limit the description of facets with ValueConstraints comprised of very long enumeration lists</remarks>
		public int MaximumConstraintEnumsToDescribe { get; set; } = 10;

		/// <summary>
		/// Determines whether numeric prefixs should be applied to IDS filenames when exporting multiple <see cref="SpecificationsGroup"/>s
		/// </summary>
		/// <remarks>Numeric prefixes are always used when a group has no name</remarks>
		public bool ApplyPrefixToSpecGroupFileNames { get; set; } = true;

		/// <summary>
		/// Default capitalization applied to exact IFC class names in <see cref="IfcTypeFacet"/> when loading or saving. (Default: <see cref="IfcTypeCaseMode.CamelCase"/>)
		/// </summary>
		public IfcTypeCaseMode DefaultIfcTypeCase { get; set; } = IfcTypeCaseMode.CamelCase;
	}
}
