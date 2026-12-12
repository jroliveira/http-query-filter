namespace Http.Query.Filter.Filters.Condition
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Linq;
    using System.Text.RegularExpressions;

    using Http.Query.Filter.Filters.Condition.Operators;
    using Http.Query.Filter.Infrastructure.Extensions;

    using static System.Net.WebUtility;
    using static System.String;
    using static System.Text.RegularExpressions.RegexOptions;
    using static Http.Query.Filter.Filters.Condition.Operators.Comparison;
    using static Http.Query.Filter.Filters.Condition.Operators.Logical;

    public sealed class Where : ReadOnlyCollection<Condition>
    {
        private const string Pattern = @"filter\[where]?(\[(?<logical>and|or)\])?(\[(?<index>\d+)\])?(\[(?<field>\w+)\])?(\[(?<comparison>gt|lt|inq)\])?$";

        private static readonly Func<string, Match> MatchKey = new Regex(Pattern, IgnoreCase | Compiled).Match;
        private static readonly IReadOnlyDictionary<string, Comparison> ComparisonOperations = new Dictionary<string, Comparison>
        {
            { "gt", GreaterThan },
            { "lt", LessThan },
            { "inq", Inq },
        };

        private static readonly IReadOnlyDictionary<string, Logical> LogicalOperations = new Dictionary<string, Logical>
        {
            { "and", And },
            { "or", Or },
        };

        internal Where(IEnumerable<Condition> conditions)
            : base(conditions.ToList())
        {
        }

        public static implicit operator Where(string query) => new Where(GetConditions(query));

        private static IEnumerable<Condition> GetConditions(string query) => IsNullOrWhiteSpace(query)
            ? new List<Condition>()
            : new List<Condition>(
                from parameter in query.TrimStart('?').Split('&')
                let separator = parameter.IndexOf('=')
                where separator >= 0
                let match = MatchKey(UrlDecode(parameter.Substring(0, separator)))
                where match.Success
                let field = match.GetValue("field")
                let value = UrlDecode(parameter.Substring(separator + 1))
                let comparison = GetOrElseOperator(match, "comparison", ComparisonOperations, Equal)
                let logical = GetOrElseOperator(match, "logical", LogicalOperations, Undefined)
                let index = ushort.TryParse(match.GetValue("index"), out var number) ? number : default
                select new Condition(field, value, comparison, logical, index));

        private static TOperator GetOrElseOperator<TOperator>(
            Match match,
            string operatorName,
            IReadOnlyDictionary<string, TOperator> operations,
            TOperator @default)
        {
            var operation = match.GetValue(operatorName).ToLower();

            return IsNullOrEmpty(operation)
                ? @default
                : operations[operation];
        }
    }
}
