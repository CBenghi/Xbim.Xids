using IdsLib.IdsSchema.XsNodes;
using IdsLib.IfcSchema;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Xbim.InformationSpecifications;
using Xbim.InformationSpecifications.Values;

namespace Xbim.InformationSpecifications.Helpers;

/// <summary>
/// Generates reasonably rich randomised sample Xids instances.
/// </summary>
public static class SampleXidsFactory
{
	/// <summary>
	/// Generates a Xids instance with specifications that demonstrate attribute constraints, which are generated based on the attributes defined in the IFC schema. 
	/// The specifications will include constraints for attributes of types that are valid for the specified schema version. 
	/// This allows for testing and demonstration of how attribute constraints can be represented in Xids based on the underlying IFC schema definitions.
	/// </summary>
	public static Xids CreateWithAttributeSpecifications(IfcSchemaVersions schema, int? seed = null)
	{
		var generator = new Generator(seed);
		Xids xids = generator.PrepareBasicXids();
		generator.AddDistinctBackingAttributeSpecifications(xids, schema); // from create with datatypes 
		DeduplicateFacetGroups(xids);
		return xids;
	}


	/// <summary>
	/// Generates a Xids instance with specifications that demonstrate measure property constraints, and type based constraints besed on the provided schemas.
	/// </summary>
	public static Xids CreateWithDataTypes(IfcSchemaVersions schema, bool addMeasures = true, bool addIfcTypesValues = true, int? seed = null)
	{
		var generator = new Generator(seed);
		Xids xids = generator.PrepareBasicXids();
		if (addMeasures)
		{
			generator.AddAllMeasurePropertySpecifications(xids, schema); // from create with datatypes 
		}
		if (addIfcTypesValues)
		{
			generator.AddAllIfcTypePropertySpecifications(xids, schema); // from create with datatypes 
		}
		DeduplicateFacetGroups(xids);
		return xids;
	}

	/// <summary>
	/// Creates a configured Xids instance with the specified number of specifications.
	/// </summary>
	/// <param name="specificationCount">The number of specifications to create. Default is 3.</param>
	/// <param name="retainBuildingSmartOnly">Indicates whether to exclude the referenced building unit facet and retain only BuildingSmart-compliant content.
	/// Default is false.</param>
	/// <param name="seed">Optional random seed for deterministic generation.</param>
	/// <returns>A configured Xids instance.</returns>
	public static Xids Create(int specificationCount = 3, bool retainBuildingSmartOnly = false, int? seed = null)
	{
		var generator = new Generator(seed);
		Xids xids = generator.PrepareBasicXids();
		for (int i = 0; i < specificationCount; i++)
			generator.AddSpecification(xids, i, retainBuildingSmartOnly);
		DeduplicateFacetGroups(xids);
		return xids;
	}

	/// <summary>
	/// Creates a new <see cref="SampleXidsBuilderContext"/> that can be composed
	/// using the fluent extension methods on <see cref="SampleXidsBuilderExtensions"/>.
	/// </summary>
	/// <param name="seed">Optional random seed for deterministic generation.</param>
	public static SampleXidsBuilderContext CreateXids(int? seed = null)
	{
		var generator = new Generator(seed);
		return new SampleXidsBuilderContext(generator.PrepareBasicXids(), generator);
	}

	internal static void DeduplicateFacetGroups(Xids xids)
	{
		var canonical = new List<FacetGroup>();
		foreach (var spec in xids.AllSpecifications())
		{
			if (spec.Applicability is not null)
			{
				var existing = canonical.FirstOrDefault(g =>
					g.RequirementOptions is null &&
					g.Description == spec.Applicability.Description &&
					g.Facets.FilterMatch(spec.Applicability.Facets));
				if (existing is not null)
					spec.Applicability = existing;
				else
					canonical.Add(spec.Applicability);
			}
			if (spec.Requirement is not null)
			{
				var existing = canonical.FirstOrDefault(g =>
					g.Description == spec.Requirement.Description &&
					g.Facets.FilterMatch(spec.Requirement.Facets) &&
					RequirementOptionsEqual(g.RequirementOptions, spec.Requirement.RequirementOptions));
				if (existing is not null)
					spec.Requirement = existing;
				else
					canonical.Add(spec.Requirement);
			}
		}
		xids.Purge();
	}

	private static bool RequirementOptionsEqual(
		IList<RequirementCardinalityOptions>? a,
		IList<RequirementCardinalityOptions>? b)
	{
		if (a is null && b is null)
			return true;
		if (a is null || b is null || a.Count != b.Count)
			return false;
		for (int i = 0; i < a.Count; i++)
		{
			if (a[i].RelatedFacetCardinality != b[i].RelatedFacetCardinality)
				return false;
		}
		return true;
	}

	internal sealed partial class Generator
	{
		private readonly XidsFaker Faker;
		private readonly Dictionary<IfcSchemaVersions, FacetGroup> referenceFacets = new();

		internal Generator(int? seed = null)
		{
			Faker = new XidsFaker(seed);
		}

	private FacetGroup GetOrMakeReferenceFacet(SchemaInfo schema, Xids xidsContext)
	{
		if (referenceFacets.TryGetValue(schema.Version, out var existing))
			return existing;

		var referencedFacet = new FacetGroup(xidsContext.FacetRepository)
		{
			Name = $"Referenced building unit for {schema.Version}",
			Guid = Guid.NewGuid().ToString(),
		};
		var typeFacet = new IfcTypeFacet
		{
			IfcType = "IfcBuilding",
		};
		referencedFacet.Facets.Add(typeFacet);
		xidsContext.FacetRepository.Add(referencedFacet);
		referenceFacets[schema.Version] = referencedFacet;
		return referencedFacet;
	}

	internal Xids PrepareBasicXids()
	{
		var xids = new Xids
		{
			// Metadata
			Name = $"My {Faker.Generic.ExcitingAdjective()} information specifications document",
			Version = $"{Faker.RandomInt(1, 3)}.{Faker.RandomInt(0, 9)}.{Faker.RandomInt(0, 9)}",
			Guid = Guid.NewGuid().ToString()
		};

		// One specifications group containing N specifications
		var group = new SpecificationsGroup(xids)
		{
			Name = $"{Faker.Construction.RibaStage()} Specifications",
			Author = $"claudio.benghi@xbim.it",
			Description = "This is a demo Information Specification requirement, which has been randomly generated for demonstration purposes.",
			Copyright = "© 2026 Claudio Benghi. This work is licensed under CC BY-SA 4.0 (attribution required, Share Alike). To view a copy of this license, visit https://creativecommons.org/licenses/by-sa/4.0/",
			Date = DateTime.Now.Date,
			Provider = Faker.Construction.Role(),
			Consumers = [.. Enumerable.Range(0, 4).Select(_ => Faker.Construction.Role())]
		};
		xids.SpecificationsGroups.Add(group);
		return xids;
	}

	internal void AddDistinctBackingAttributeSpecifications(Xids xids, IfcSchemaVersions schemaRequest)
	{
		var schemas = SchemaInfo.GetSchemas(schemaRequest);
		foreach (var schema in schemas)
		{
			var validtypeNames = SchemaInfo.AllDataTypes.Where(x => x.ValidSchemaVersions.HasFlag(schemaRequest)).Select(x => x.IfcDataTypeClassName).ToList();
			var validPairs = GetAttributeAndBackingTypes(schema).ToList();
			var filtered = validPairs
				.Where(x => validtypeNames.Contains(x.backingIfc.ToUpperInvariant()))
				.GroupBy(x => x.backingIfc)
				.Select(g => g.First())
				.ToList()
				.Where(f => !f.backingIfc.EndsWith("enum", StringComparison.OrdinalIgnoreCase))
				.ToList();

			foreach (var item in filtered)
			{
				var _ = AddSpecification(xids, item.attributeName, item.backingIfc, schema);
			}
		}
	}

	private static IEnumerable<(string attributeName, string backingIfc)> GetAttributeAndBackingTypes(SchemaInfo schema)
	{
		foreach (var item in schema.GetAttributeNames())
		{
			var types = schema.GetAttributesIfcTypes([item]).ToList();
			if (types.Count() != 1)
				continue;
			yield return (item, types[0]);
		}
	}

	internal void AddAllIfcTypePropertySpecifications(Xids xids, IfcSchemaVersions ids_schema)
	{
		var sInfo = SchemaInfo.GetSchemas(ids_schema).First();
		// get all the types in the schema and create a spec for each

		HashSet<string> alreadyDone = new();
		foreach (var dataTypeInformation in SchemaInfo.AllDataTypes.Where(x => x.Measure is null))
		{
			if (dataTypeInformation.BackingType is null)
				continue;
			if (alreadyDone.Contains(dataTypeInformation.BackingType))
				continue;
			// check schema compliance
			if (!dataTypeInformation.ValidSchemaVersions.HasFlag(ids_schema))
				continue;
			var _ = AddSpecification(xids, dataTypeInformation, ids_schema);
			alreadyDone.Add(dataTypeInformation.BackingType);
		}
	}

	private Specification? AddSpecification(Xids xids, string attributeName, string backingIfc, SchemaInfo schema)
	{
		var att = schema.GetAttributesXsdTypes([attributeName]).FirstOrDefault();
		if (att == null)
			return null;
		NetTypeName thistype = ValueConstraint.GetNamedTypeFromXsd(att);
		var constraintVals = GetTypeConstraints(thistype).ToList(); // just to check if we can generate some constraints for this type, otherwise skip
		if (constraintVals.Count == 0)
			return null;

		var xids_schema = IfcSchemaVersionHelper.FromIds(schema.Version);
		var spec = xids.PrepareSpecification(xids_schema);
		spec.Name = $"Attribute {attributeName} {Faker.Generic.ExampleSynonym()}";
		spec.Description = $"Demonstrates an attribute constraints for the {backingIfc} type";

		spec.Applicability ??= new FacetGroup(xids.FacetRepository);
		spec.Applicability.Name = $"Att {attributeName} {Faker.Generic.RequestSynonym()}";
		spec.Applicability.Facets.Add(CreateAttributeFacetFor(attributeName));

		spec.Requirement ??= new FacetGroup(xids.FacetRepository);
		foreach (var constraintValue in constraintVals)
		{
			var facet = CreateAttributeFacetFor(attributeName);
			facet.AttributeValue ??= new ValueConstraint(thistype);
			facet.AttributeValue?.AddAccepted(constraintValue);
			spec.Requirement.Facets.Add(facet);
		}
		return spec;
	}

	private static AttributeFacet CreateAttributeFacetFor(string attributeName)
	{
		var t = new AttributeFacet
		{
			AttributeName = attributeName
		};
		return t;
	}

	internal void AddAllMeasurePropertySpecifications(Xids xids, IfcSchemaVersions ids_schema)
	{
		var sInfo = SchemaInfo.GetSchemas(ids_schema).First();
		// get all the types in the schema and create a spec for each
		foreach (var dataTypeInformation in SchemaInfo.AllDataTypes.Where(x => x.Measure is not null))
		{
			// check schema compliance
			if (!dataTypeInformation.ValidSchemaVersions.HasFlag(ids_schema))
				continue;
			if (dataTypeInformation.IfcDataTypeClassName == "IFCINTEGERCOUNTRATEMEASURE")
				continue; // skip because change type across schemas
			var spec = AddSpecification(xids, dataTypeInformation.Measure!, ids_schema);
		}
	}

	private Specification? AddSpecification(Xids xids, IfcDataTypeInformation type, IfcSchemaVersions ids_schema)
	{
		if (type.IfcDataTypeClassName == "IFCBINARY")
			return null;
		var xids_schema = IfcSchemaVersionHelper.FromIds(ids_schema);
		var spec = xids.PrepareSpecification(xids_schema);
		spec.Name = $"{type.IfcDataTypeClassName} {Faker.Generic.ExampleSynonym()}";
		spec.Description = $"Required for the {Faker.Construction.Role()} {Faker.Construction.RequestSynonym()}";
		var istructions = new StringBuilder($"The property will be contain the information of the {type.IfcDataTypeClassName} for the related entity.");
		spec.Instructions = istructions.ToString();

		spec.Applicability ??= new FacetGroup(xids.FacetRepository);
		spec.Applicability.Name = $"{type.IfcDataTypeClassName} {Faker.Generic.RequestSynonym()}";
		spec.Applicability.Facets.Add(CreatePropertyFacet(type));

		spec.Requirement ??= new FacetGroup(xids.FacetRepository);
		spec.Requirement.Name = $"has value compatible for {type.IfcDataTypeClassName}";
		var thistype = ValueConstraint.GetNamedTypeFromXsd(type.BackingType);

		foreach (var item in GetTypeConstraints(thistype))
		{
			var facet = CreatePropertyFacet(type);
			facet.PropertyValue ??= new ValueConstraint(thistype);
			facet.PropertyValue?.AddAccepted(item);
			spec.Requirement.Facets.Add(facet);
		}

		return spec;
	}

	private IEnumerable<IValueConstraintComponent> GetTypeConstraints(NetTypeName thistype)
	{
		if (thistype == NetTypeName.Undefined)
			yield break;
		if (thistype == NetTypeName.Boolean)
		{
			yield return new PatternConstraint("true|false");
			yield break;
		}
		foreach (var item in GetValues(thistype))
		{
			var asStr = ValueConstraint.PersistValue(item, thistype);
			if (!string.IsNullOrEmpty(asStr))
			{
				if (thistype == NetTypeName.Uri // uri do not accept range
					|| thistype == NetTypeName.String // strings also do not accept range
					|| Faker.RandomBool())
					yield return new ExactConstraint(asStr!); // bang is needed for netstandard20
				else
				{
					if (Faker.RandomBool())
					{
						yield return new RangeConstraint(
							asStr,
							Faker.RandomBool(),
							null,
							Faker.RandomBool()
							);
					}
					else
					{
						yield return new RangeConstraint(
							null,
							Faker.RandomBool(),
							asStr,
							Faker.RandomBool()
							);
					}
				}
			}
		}
	}

	private IfcPropertyFacet CreatePropertyFacet(IfcDataTypeInformation type)
	{
		var t = new IfcPropertyFacet
		{
			PropertySetName = Faker.Ifc.Pset(),
			PropertyName = $"{Faker.Construction.Activity()} {Faker.Construction.Role()}",
			DataType = type.IfcDataTypeClassName.ToUpper()
		};
		return t;
	}

	private IEnumerable<object> GetValues(NetTypeName thistype)
	{
		if (thistype == NetTypeName.String)
		{
			yield return Faker.Lorem.Word();
			yield return Faker.Lorem.Word();
		}
		else if (thistype == NetTypeName.Double)
		{
			yield return Faker.RandomDouble(12, 45);
			yield return Faker.RandomDouble(12, 45);
		}
		else if (thistype == NetTypeName.Integer)
		{
			yield return Faker.RandomInt(12, 45)!;
			yield return Faker.RandomInt(12, 45)!;
		}
		else if (thistype == NetTypeName.Boolean)
		{
			yield return Faker.RandomBool();
		}
		else if (thistype == NetTypeName.Date)
		{
			yield return new DateTime(2026, 12, 31);
			yield return new DateTime(2026, 11, 1);
			yield return new DateTime(2042, 3, 21);
			yield return new DateTime(2052, 8, 11);
			yield return new DateTime(1971, 9, 6);
			yield return new DateTime(1975, 11, 15);
		}
		else if (thistype == NetTypeName.DateTime)
		{
			yield return new DateTime(2026, 12, 31, 7, 9, 11);
			yield return new DateTime(2026, 11, 1, 9, 11, 7);
			yield return new DateTime(2042, 3, 21, 7, 2, 55);
			yield return new DateTime(2052, 8, 11, 3, 3, 33);
			yield return new DateTime(1971, 9, 6, 14, 23, 45);
			yield return new DateTime(1975, 11, 15, 14, 23, 45);
		}
		else if (thistype == NetTypeName.Duration)
		{
			yield return new Duration(false, 0, 0, 0, 2, 30, 15m); // 02:30:15
			yield return new Duration(false, 0, 0, 1, 12, 0, 0m);  // 1 day, 12 hours
			yield return new Duration(false, 0, 0, 0, 0, 5, 30m);  // 5 min 30 sec
			yield return (Duration)TimeSpan.FromMinutes(90);       // 01:30:00
			yield return (Duration)TimeSpan.FromTicks(10_000_000);  // exactly 1 second
			yield return new Duration("P3DT4H15M30S");
		}
		else if (thistype == NetTypeName.Time)
		{
			yield return new TimeOfDay(new TimeSpan(3, 6, 12));
			yield return new TimeOfDay(new TimeSpan(3, 6, 12), new TimeSpan(1, 0, 0));
			yield return new TimeOfDay(new TimeSpan(3, 6, 12), new TimeSpan(-1, 0, 0));

			yield return new TimeOfDay(new TimeSpan(18, 6, 12));
			yield return new TimeOfDay(new TimeSpan(18, 6, 12), new TimeSpan(1, 0, 0));
			yield return new TimeOfDay(new TimeSpan(18, 6, 12), new TimeSpan(-1, 0, 0));
			yield return new TimeOfDay(new TimeSpan(18, 6, 12), new TimeSpan(+4, 0, 0));
		}
		else if (thistype == NetTypeName.Uri)
		{
			yield return new Uri(Faker.Internet.Url());
			yield return new Uri(Faker.Internet.Url());
		}
		else
		{
			// throw new NotImplementedException($"Handling for type {thistype} is not implemented.");
		}
	}

	private Specification AddSpecification(Xids xids, IfcMeasureInformation measure, IfcSchemaVersions ids_schema)
	{
		var xids_schema = IfcSchemaVersionHelper.FromIds(ids_schema);
		var spec = xids.PrepareSpecification(xids_schema);
		spec.Name = $"{measure.Description} {Faker.Generic.ExampleSynonym()}";
		spec.Description = $"Required for the {Faker.Construction.Role()} {Faker.Construction.RequestSynonym()}";
		var istructions = new StringBuilder($"The property will be contain the information of the {measure.DefaultDisplay} for the related entity.\r\n");
		istructions.Append($"Its unit in the IDS exchange file is interpreted in {measure.DefaultDisplay}");
		if (!string.IsNullOrEmpty(measure.Unit))
		{
			istructions.Append('(');
			istructions.Append(measure.Unit);

			if (!string.IsNullOrEmpty(measure.UnitSymbol) && measure.UnitSymbol != measure.DefaultDisplay)
				istructions.Append("/ " + measure.Unit);
			istructions.Append(')');
		}
		istructions.AppendLine();
		istructions.AppendLine($"IFC models will have the property stored as {measure.UnitTypeEnum}");

		spec.Instructions = istructions.ToString();

		spec.Applicability ??= new FacetGroup(xids.FacetRepository);
		spec.Applicability.Name = $"{measure.Description}";
		spec.Applicability.Facets.Add(CreatePropertyFacet(measure, false));

		spec.Requirement ??= new FacetGroup(xids.FacetRepository);
		spec.Requirement.Name = $"has value compatible with {measure.DefaultDisplay}";
		spec.Requirement.Facets.Add(CreatePropertyFacet(measure, true));
		return spec;
	}

	internal Specification AddSpecification(Xids xids, int index, bool retainBuildingSmartOnly)
	{
		var schema = Faker.PickRandom([IfcSchemaVersion.IFC2X3, IfcSchemaVersion.IFC4, IfcSchemaVersion.IFC4X3]);
		var spec = xids.PrepareSpecification([schema]);
		var ts = IfcSchemaVersionHelper.ToIds(schema);
		var sInfo = SchemaInfo.GetSchemas(ts).FirstOrDefault()!;

		spec.Name = $"{Faker.Generic.RequestSynonym().FirstCharToUpper()} of the {Faker.Construction.Role().ToLower()} at {Faker.Construction.RibaStage()} (#{index + 1})";
		spec.Description = Faker.Construction.Sentence();
		spec.Instructions = Faker.Construction.Sentence();

		// Applicability — what the spec selects
		spec.Applicability ??= new FacetGroup(xids.FacetRepository);
		spec.Applicability.Name = $"{Faker.Generic.Subset().FirstCharToUpper()} {Faker.Construction.BuildingPart()} with {Faker.Construction.EngineeringOrFunctionalNeeds()} {Faker.Generic.RequestSynonym()}";
		var typeFacet = CreateTypeFacet(sInfo);
		spec.Applicability.Facets.Add(typeFacet);
		spec.Applicability.Facets.Add(Faker.PickRandom(GetFacetOptions(retainBuildingSmartOnly, typeFacet.IfcType, sInfo, xids).ToList()));

		// Requirement — what must be true
		spec.Requirement ??= new FacetGroup(xids.FacetRepository);
		spec.Requirement.Name = $"{Faker.Generic.ShouldSynonimExpression()} {Faker.Generic.SatisfyingSynonim()} {Faker.Generic.RequestSynonym()}";
		for (int i = 0; i < 3; i++)
		{
			var temp = Faker.PickRandom(GetFacetOptions(retainBuildingSmartOnly, typeFacet.IfcType, sInfo, xids).ToList());
			if (temp is FacetBase fb)
			{
				fb.Instructions = Faker.Construction.Sentence();
				fb.Uri = Faker.Ifc.BsddUri(temp.GetType().Name);
			}
			spec.Requirement.Facets.Add(temp);
		}
		foreach (var item in spec.Requirement.Facets)
		{
			var cardinality = Faker.PickRandom(RequirementCardinalityOptions.GetAllowedCardinality(item));
			// if the cardinality is prohibited on a property, the datatype needs to be empty
			if (item is IfcPropertyFacet prop)
			{
				if (cardinality == RequirementCardinalityOptions.Cardinality.Prohibited)
				{
					prop.DataType = string.Empty;
					prop.PropertyValue = null;
				}
				else if (cardinality == RequirementCardinalityOptions.Cardinality.Optional && string.IsNullOrEmpty(prop.DataType))
				{
					// we must have a datatype, if we don't and it's difficult to create we just make it expected
					cardinality = RequirementCardinalityOptions.Cardinality.Expected;
				}
			}
			spec.Requirement.SetRequirementCardinalityOption(item, cardinality);
		}
		return spec;
	}

	private IEnumerable<IFacet> GetFacetOptions(bool retainBuildingSmartOnly, ValueConstraint? ifcType, SchemaInfo schema, Xids xidsContext)
	{
		yield return CreateClassificationFacet(ifcType);
		yield return CreatePropertyFacet(ifcType, schema);
		yield return CreatePropertyFacet(ifcType, schema); // double the chance to get property
		yield return CreateAttributeFacet(ifcType, schema);
		yield return CreatePartOfFacet(schema);
		yield return CreateMaterialFacet();
		if (!retainBuildingSmartOnly)
		{
			yield return CreateRelationFacet(schema, xidsContext);
			yield return CreateDocumentFacet();
		}
	}

	private DocumentFacet CreateDocumentFacet() =>
		new()
		{
			DocName = $"{Faker.Construction.Activity()} instructions",
			DocId = Faker.PickRandom(["PDF", "DOCX", "XLSX", "TXT", "IFC"]),
			DocLocation = Faker.Internet.Url(),
			DocIntendedUse = $"We need to ensure that the documentation is available online for the {Faker.Construction.Role()}.",
			DocPurpose = $"Satisfy {Faker.Construction.Role()} documentation requirements as well."
		};

	private IfcRelationFacet CreateRelationFacet(SchemaInfo schema, Xids xidsContext)
	{
		return new IfcRelationFacet
		{
			Source = GetOrMakeReferenceFacet(schema, xidsContext),
			Relation = IfcRelationFacet.RelationType.ContainedElements.ToString()
		};
	}

	private MaterialFacet CreateMaterialFacet() =>
		new()
		{
			Value = $"{Faker.Construction.MaterialAdjective()} {Faker.Construction.Material()} {Faker.RandomInt(0, 999)}"
		};
	}

	/// <summary>
	/// Provides simplistic mappings between a few IFC entity types and industry classification systems.
	/// </summary>
	public static readonly (string IfcEntity, string System, string Code, string Description)[] KnownClassifications =
	[
		// ── IfcWall ──
		("IfcWall", "Uniclass 2015", "EF_25_10", "External walls"),
		("IfcWall", "Uniclass 2015", "EF_25_30", "Internal walls and partitions"),
		("IfcWall", "OmniClass", "21-01 10 10 10", "Foundation walls"),
		("IfcWall", "OmniClass", "21-02 20 10", "Exterior wall construction"),
		("IfcWall", "OmniClass", "21-03 10 10", "Interior partitions"),
		("IfcWall", "CI/SfB", "(21)", "External walls"),
		("IfcWall", "CI/SfB", "(22)", "Internal walls and partitions"),
		("IfcWall", "NRM1 (RICS)", "2.5", "External walls"),
		("IfcWall", "NRM1 (RICS)", "2.7", "Internal walls and partitions"),
		("IfcWall", "MasterFormat (CSI)", "04 20 00", "Unit masonry (including masonry walls)"),
		("IfcWall", "MasterFormat (CSI)", "09 21 00", "Plaster and gypsum board assemblies"),
		// ── IfcBeam ──
		("IfcBeam", "Uniclass 2015", "Ss_20_20_75", "Structural beam systems"),
		("IfcBeam", "Uniclass 2015", "Ss_20_20_75_30", "Heavy steel beam systems"),
		("IfcBeam", "Uniclass 2015", "Ss_20_20_75_65", "Precast concrete beam systems"),
		("IfcBeam", "Uniclass 2015", "Ss_20_20_75_70", "Reinforced concrete beam systems"),
		("IfcBeam", "Uniclass 2015", "Ss_20_20_75_85", "Timber beam systems"),
		("IfcBeam", "Uniclass 2015", "Ss_20_05_15_71", "Reinforced concrete pilecap and ground beam foundation systems"),
		("IfcBeam", "Uniclass 2015", "Ss_20_05_15_80", "Steel ground beam foundation systems"),
		("IfcBeam", "Uniclass 2015", "EF_20_10", "Superstructure frame"),
		("IfcBeam", "Uniclass 2015", "Pr_20_85_08_11", "Carbon steel beams"),
		("IfcBeam", "OmniClass", "21-02 10 10", "Floor structural frame"),
		("IfcBeam", "OmniClass", "21-02 10 10 10", "Floor structural columns and beams"),
		("IfcBeam", "CI/SfB", "(16)", "Foundations (ground beams)"),
		("IfcBeam", "CI/SfB", "(28)", "Structural frame members"),
		("IfcBeam", "NRM1 (RICS)", "2.1", "Frame"),
		("IfcBeam", "IFC", "IfcBeam", "Beam entity (general)"),
		("IfcBeam", "IFC", "IfcBeamStandardCase", "Standard beam (extruded profile)"),
		("IfcBeam", "MasterFormat (CSI)", "03 30 00", "Cast-in-place concrete (beams)"),
		("IfcBeam", "MasterFormat (CSI)", "05 12 00", "Structural steel framing"),
		("IfcBeam", "MasterFormat (CSI)", "06 17 00", "Shop-fabricated structural wood (glulam beams)"),
		// ── IfcSlab ──
		("IfcSlab", "Uniclass 2015", "Ss_30", "Roof, floor and paving systems"),
		("IfcSlab", "Uniclass 2015", "Ss_30_12_05", "Beam and block floor systems"),
		("IfcSlab", "Uniclass 2015", "Ss_30_12_15", "Concrete plank floor systems"),
		("IfcSlab", "Uniclass 2015", "Ss_30_12_30_70", "Reinforced concrete floor slab systems"),
		("IfcSlab", "Uniclass 2015", "Ss_30_12_30_65", "Precast concrete floor slab systems"),
		("IfcSlab", "Uniclass 2015", "Ss_30_12_30_15", "Composite metal deck floor slab systems"),
		("IfcSlab", "Uniclass 2015", "EF_30_20", "Floors"),
		("IfcSlab", "Uniclass 2015", "EF_30_10", "Roof"),
		("IfcSlab", "OmniClass", "21-02 20 20", "Roof construction"),
		("IfcSlab", "OmniClass", "21-02 10 20", "Floor construction"),
		("IfcSlab", "OmniClass", "21-01 10 20", "Foundation slab on grade"),
		("IfcSlab", "CI/SfB", "(23)", "Floors and roof decks"),
		("IfcSlab", "CI/SfB", "(27)", "Roofs"),
		("IfcSlab", "NRM1 (RICS)", "2.3", "Upper floors"),
		("IfcSlab", "NRM1 (RICS)", "2.4", "Roof"),
		("IfcSlab", "NRM1 (RICS)", "1.1.3", "Lowest floor construction"),
		("IfcSlab", "MasterFormat (CSI)", "03 30 00", "Cast-in-place concrete (slabs)"),
		("IfcSlab", "MasterFormat (CSI)", "03 40 00", "Precast concrete"),
		("IfcSlab", "MasterFormat (CSI)", "05 31 00", "Steel decking"),
		// ── IfcColumn ──
		("IfcColumn", "Uniclass 2015", "Ss_20_20", "Superstructure frame systems"),
		("IfcColumn", "Uniclass 2015", "Ss_20_20_15_30", "Heavy steel frame systems"),
		("IfcColumn", "Uniclass 2015", "Ss_20_20_15_70", "Reinforced concrete frame systems"),
		("IfcColumn", "Uniclass 2015", "Ss_20_20_15_65", "Precast concrete frame systems"),
		("IfcColumn", "Uniclass 2015", "Ss_20_20_15_85", "Timber frame systems"),
		("IfcColumn", "Uniclass 2015", "EF_20_10", "Superstructure frame"),
		("IfcColumn", "OmniClass", "21-02 10 10", "Floor structural frame"),
		("IfcColumn", "OmniClass", "21-02 10 10 10", "Floor structural columns and beams"),
		("IfcColumn", "CI/SfB", "(28)", "Structural frame members"),
		("IfcColumn", "NRM1 (RICS)", "2.1", "Frame"),
		("IfcColumn", "MasterFormat (CSI)", "03 30 00", "Cast-in-place concrete (columns)"),
		("IfcColumn", "MasterFormat (CSI)", "05 12 00", "Structural steel framing"),
		("IfcColumn", "MasterFormat (CSI)", "06 11 00", "Wood framing"),
		// ── IfcDoor ──
		("IfcDoor", "Uniclass 2015", "Ss_25_30_20", "Door, shutter and hatch systems"),
		("IfcDoor", "Uniclass 2015", "Ss_25_30_20_25", "Doorset systems"),
		("IfcDoor", "Uniclass 2015", "Ss_25_30_20_16", "Collapsible gate and grille doorset systems"),
		("IfcDoor", "Uniclass 2015", "Ss_25_30_20_30", "Framed door panel systems"),
		("IfcDoor", "Uniclass 2015", "Ss_25_30_20_75", "Roller shutter systems"),
		("IfcDoor", "Uniclass 2015", "Ss_25_30_20_80", "Sectional overhead door systems"),
		("IfcDoor", "Uniclass 2015", "EF_25_10", "External walls (external doors)"),
		("IfcDoor", "Uniclass 2015", "EF_25_30", "Internal walls and partitions (internal doors)"),
		("IfcDoor", "OmniClass", "21-02 20 30", "Exterior doors"),
		("IfcDoor", "OmniClass", "21-03 10 30", "Interior doors"),
		("IfcDoor", "OmniClass", "21-03 10 30 10", "Interior swinging doors"),
		("IfcDoor", "OmniClass", "21-03 10 30 30", "Interior sliding doors"),
		("IfcDoor", "CI/SfB", "(31)", "Windows and external doors"),
		("IfcDoor", "CI/SfB", "(32)", "Internal doors"),
		("IfcDoor", "NRM1 (RICS)", "2.6", "Windows and external doors"),
		("IfcDoor", "NRM1 (RICS)", "2.7", "Internal walls and partitions (internal doors)"),
		("IfcDoor", "MasterFormat (CSI)", "08 11 00", "Metal doors and frames"),
		("IfcDoor", "MasterFormat (CSI)", "08 14 00", "Wood doors"),
		("IfcDoor", "MasterFormat (CSI)", "08 31 00", "Access doors and panels"),
		("IfcDoor", "MasterFormat (CSI)", "08 33 00", "Coiling doors and grilles"),
	];

	internal sealed partial class Generator
	{
	private IfcClassificationFacet CreateClassificationFacet(ValueConstraint? ifcType)
	{
		if (ifcType is not null && ifcType.IsSingleExact<string>(out var typeName))
		{
			var validClass = KnownClassifications.Where(x => x.IfcEntity == typeName).ToList();
			if (validClass.Count > 0)
			{
				var selected = Faker.PickRandom(validClass);
				var t = new IfcClassificationFacet
				{
					ClassificationSystem = selected.System,
					Identification = selected.Code
				};
				return t;
			}
		}
		return new IfcClassificationFacet
		{
			ClassificationSystem = "DummyClassification",
			Identification = Faker.PickRandom(["DummyVal1", "DummyVal2", ""])
		};
	}

	private IfcTypeFacet CreateTypeFacet(SchemaInfo schema)
	{
		var typeName = Faker.PickRandom(["IfcWall", "IfcBeam", "IfcSlab", "IfcColumn", "IfcDoor"]);
		var t = new IfcTypeFacet
		{
			IfcType = typeName
		};
		var b = Faker.RandomBool();
		if (b)
		{
			var cls = schema[typeName]!.PredefinedTypeValues;
			if (cls is not null && cls.Any())
				t.PredefinedType = Faker.PickRandom(cls.ToList());
		}
		return t;
	}

	private IfcPropertyFacet CreatePropertyFacet(IfcMeasureInformation measure, bool addValue)
	{
		var thisPropertyFacet = new IfcPropertyFacet
		{
			PropertySetName = Faker.Ifc.Pset(),
			PropertyName = $"{Faker.Construction.Activity()} {Faker.Construction.Role()}",
			DataType = measure.IfcMeasure.ToUpper()
		};
		if (addValue)
		{
			if (Faker.RandomBool())
				thisPropertyFacet.PropertyValue = new ValueConstraint(NetTypeName.Double, Faker.RandomDouble(3, 13).ToString("N2", CultureInfo.InvariantCulture));
			else
				thisPropertyFacet.PropertyValue = CreateRandomRange();
		}
		return thisPropertyFacet;
	}

	private ValueConstraint? CreateRandomRange()
	{
		var ret = new ValueConstraint(NetTypeName.Double);
		ret.AddAccepted(new RangeConstraint(
			Faker.RandomDouble(3, 13).ToString("N2", CultureInfo.InvariantCulture),
			Faker.RandomBool(),
			Faker.RandomDouble(15, 23).ToString("N2", CultureInfo.InvariantCulture),
			Faker.RandomBool()
			));
		return ret;
	}

	private IfcPropertyFacet CreatePropertyFacet(ValueConstraint? ifcType, SchemaInfo schema)
	{
		var standardProp = Faker.RandomBool();

		// attempt relevant property
		if (standardProp && ifcType is not null && ifcType.IsSingleExact<string>(out var typeName))
		{
			var psets = schema.PropertySets.Where(x => x.ApplicableClasses.Contains(typeName));
			if (psets.Any())
			{
				var pset = Faker.PickRandom(psets.ToList());
				var props = pset.Properties.OfType<SingleValuePropertyType>()
					.Where(p => SchemaInfo.AllDataTypes.Any(d =>
						d.ValidSchemaVersions.HasFlag(schema.Version) &&
						d.IfcDataTypeClassName.Equals(p.DataType, StringComparison.OrdinalIgnoreCase)));
				if (props.Any())
				{
					var prop = Faker.PickRandom(props.ToList());
					return new IfcPropertyFacet
					{
						PropertySetName = pset.Name,
						PropertyName = prop.Name,
						DataType = prop.DataType,
						PropertyValue = GetPropertyValue(prop.DataType)
					};
				}
			}
		}
		// any random property
		var t = new IfcPropertyFacet
		{
			PropertySetName = Faker.Ifc.Pset(),
			PropertyName = $"{Faker.Construction.Activity()} {Faker.Construction.Role()}",
		};
		if (Faker.RandomBool())
		{
			t.DataType = "IfcLabel";
			t.PropertyValue = Faker.Lorem.Word().FirstCharToUpper();
		}
		return t;
	}

	private ValueConstraint? GetPropertyValue(string dataType)
	{
		if (dataType == null)
			return null;
		var gotten = ValueConstraint.TryGetNetType(dataType, out var dt);
		if (!gotten)
			return null;

		// see what's possible
		var compatible = ValueConstraint.CompatibleConstraints(dt);
		ValueConstraint retValue;
		var filterPercent = Faker.RandomDouble();

		if (dt == NetTypeName.String)
		{
			if (filterPercent < 0.3 && compatible.Contains(ValueConstraint.Constraints.pattern))
			{
				retValue = new ValueConstraint();
				retValue.AddAccepted(new PatternConstraint("[ABC]{3}"));
			}
			else if (filterPercent < 0.5 && compatible.Contains(ValueConstraint.Constraints.enumeration))
			{
				retValue = new ValueConstraint();
				retValue.AddAccepted(new ExactConstraint(Faker.Lorem.Word()));
				retValue.AddAccepted(new ExactConstraint(Faker.Lorem.Word()));
			}
			else
				retValue = Faker.Lorem.Word();
		}
		else if (
			dt == NetTypeName.Double
			|| dt == NetTypeName.Integer
			)
		{
			string format = dt switch
			{
				NetTypeName.Double => "N2",
				NetTypeName.Integer => "N0",
				_ => "N2"
			};

			if (filterPercent < 0.3 && compatible.Contains(ValueConstraint.Constraints.minInclusive))
			{
				retValue = new ValueConstraint();
				retValue.AddAccepted(new RangeConstraint()
				{
					MinValue = Faker.RandomDouble(4, 10).ToString(format, CultureInfo.InvariantCulture),
					MaxValue = Faker.RandomDouble(13, 18).ToString(format, CultureInfo.InvariantCulture),
					MinInclusive = Faker.RandomBool(),
					MaxInclusive = Faker.RandomBool(),
				});
			}
			else if (filterPercent < 0.5 && compatible.Contains(ValueConstraint.Constraints.enumeration))
			{
				retValue = new ValueConstraint();
				retValue.AddAccepted(new ExactConstraint(Faker.RandomDouble(12, 45).ToString(format, CultureInfo.InvariantCulture)));
				retValue.AddAccepted(new ExactConstraint(Faker.RandomDouble(12, 45).ToString(format, CultureInfo.InvariantCulture)));
			}
			else
				retValue = Faker.RandomDouble(12, 45).ToString(format, CultureInfo.InvariantCulture);
		}
		else if (dt == NetTypeName.Boolean)
		{
			retValue = new ValueConstraint(NetTypeName.Boolean);
			retValue.AddAccepted(new PatternConstraint(ValueConstraint.PersistValue(Faker.RandomBool(), NetTypeName.Boolean) ?? "True"));
		}
		else if (dt == NetTypeName.Duration)
		{
			var duration = new Duration(false,
										Faker.RandomInt(0, 2),  // years
										Faker.RandomInt(0, 11), // months
										Faker.RandomInt(0, 30), // days
										Faker.RandomInt(0, 23), // hours
										Faker.RandomInt(0, 59), // minutes
										(decimal)Faker.RandomInt(0, 59)); // seconds
			retValue = new ValueConstraint(NetTypeName.Duration, ValueConstraint.PersistValue(duration, NetTypeName.Duration) ?? "P0D");
		}
		else
		{
			// at this stage it should be safe to use the xml value, as xids is more tolerant of invalid values	
			retValue = new ValueConstraint(XsTypes.GetDefaultEmptyValue(ValueConstraint.ConvertToXsType(dt)));
		}
		retValue.BaseType = dt;

		// structure constraint
		int? lenCon = (compatible.Contains(ValueConstraint.Constraints.length)) ? Faker.RandomInt(6, 8) : null;
		int? minLenCon = (compatible.Contains(ValueConstraint.Constraints.minLength)) ? Faker.RandomInt(0, 2) : null;
		int? maxLenCon = (compatible.Contains(ValueConstraint.Constraints.maxLength)) ? Faker.RandomInt(8, 10) : null;
		int? fracDigi = (compatible.Contains(ValueConstraint.Constraints.fractionDigits)) ? Faker.RandomInt(0, 3) : null;
		int? totDigi = (compatible.Contains(ValueConstraint.Constraints.totalDigits)) ? Faker.RandomInt(8, 10) : null;

		if (lenCon is not null ||
			minLenCon is not null ||
			maxLenCon is not null ||
			fracDigi is not null ||
			totDigi is not null)
		{
			if (lenCon.HasValue && (minLenCon.HasValue || maxLenCon.HasValue))
			{
				var choice = Faker.RandomDouble(0, 1);
				if (choice < 0.3)
					lenCon = null; // drop length constraint to avoid conflict with min/max
				else if (choice < 0.6)
				{
					minLenCon = null;
					maxLenCon = null;
				}
				else
				{
					minLenCon = lenCon;
					maxLenCon = lenCon;
				}
			}

			var tmp = new StructureConstraint()
			{
				Length = lenCon,
				MinLength = minLenCon,
				MaxLength = maxLenCon,
				FractionDigits = fracDigi,
				TotalDigits = totDigi
			};
			retValue.AddAccepted(tmp);
		}
		return retValue;
	}

	private AttributeFacet CreateAttributeFacet(ValueConstraint? ifcType, SchemaInfo schema)
	{
		var t =
		new AttributeFacet
		{
			AttributeName = Faker.PickRandom(["Name", "Description", "ObjectType", "Tag"]),
			AttributeValue = Faker.Lorem.Word()
		};
		return t;
	}

	private static readonly IList<PartOfFacet.PartOfRelation> partOfRelations = [.. Enum.GetValues(typeof(PartOfFacet.PartOfRelation)).Cast<PartOfFacet.PartOfRelation>()];

	private PartOfFacet CreatePartOfFacet(SchemaInfo schema)
	{
		var rel = Faker.PickRandom(partOfRelations);
		var t = rel switch
		{
			PartOfFacet.PartOfRelation.IfcRelAggregates => "IfcWall", // IfcObjectDefinition
			PartOfFacet.PartOfRelation.IfcRelAssignsToGroup => "IfcSystem", // ifcGroup
			PartOfFacet.PartOfRelation.IfcRelContainedInSpatialStructure => "IfcBuildingStorey", // IFCSPATIALSTRUCTUREELEMENT / IFCSPATIALELEMENT
			PartOfFacet.PartOfRelation.IfcRelNests => "IfcWall", // IfcObjectDefinition
			PartOfFacet.PartOfRelation.IfcRelVoidsFillsElement => "IfcWall", // ifcElement
			_ => "IfcBuildingStorey"
		};

		return new PartOfFacet
		{
			EntityType = new IfcTypeFacet() { IfcType = t },
			EntityRelation = rel.ToString(),
		};
	}
	}
}
