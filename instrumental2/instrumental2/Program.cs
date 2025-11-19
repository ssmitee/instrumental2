using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public interface IGraphQLQueryBuilder
{
    IGraphQLQueryBuilder AddField(string fieldName);
    IGraphQLQueryBuilder AddNestedField(string fieldName, Action<IGraphQLQueryBuilder> nestedBuilderAction);
    IGraphQLQueryBuilder AddFilter(string field, string @operator, object value);
    IGraphQLQueryBuilder AddPagination(int? first = null, int? last = null, string before = null, string after = null);
    IGraphQLQueryBuilder AddSort(string field, bool ascending = true);
    string Build();
}

public class GraphQLQueryBuilder : IGraphQLQueryBuilder
{
    private readonly StringBuilder _query;
    private readonly List<string> _fields;
    private readonly List<string> _arguments;

    public GraphQLQueryBuilder(string operationType, string operationName)
    {
        _query = new StringBuilder();
        _query.Append($"{operationType} {operationName} {{ ");
        _fields = new List<string>();
        _arguments = new List<string>();
    }

    public IGraphQLQueryBuilder AddField(string fieldName)
    {
        _fields.Add(fieldName);
        return this;
    }

    public IGraphQLQueryBuilder AddNestedField(string fieldName, Action<IGraphQLQueryBuilder> nestedBuilderAction)
    {
        var nestedBuilder = new GraphQLQueryBuilder("", "");
        nestedBuilderAction(nestedBuilder);
        var nestedQuery = nestedBuilder.Build();
        var nestedFields = nestedQuery.TrimEnd().TrimEnd('}', ' ');
        _fields.Add($"{fieldName} {{ {nestedFields} }}");
        return this;
    }

    public IGraphQLQueryBuilder AddFilter(string field, string @operator, object value)
    {
       
        _arguments.Add($"{field}: {_FormatValue(value)}");
        return this;
    }

    public IGraphQLQueryBuilder AddPagination(int? first = null, int? last = null, string before = null, string after = null)
    {
        if (first.HasValue) _arguments.Add($"first: {first.Value}");
        if (last.HasValue) _arguments.Add($"last: {last.Value}");
        if (!string.IsNullOrEmpty(before)) _arguments.Add($"before: \"{before}\"");
        if (!string.IsNullOrEmpty(after)) _arguments.Add($"after: \"{after}\"");
        return this;
    }

    public IGraphQLQueryBuilder AddSort(string field, bool ascending = true)
    {
    
        var orderValue = ascending ? "ASC" : "DESC";
        _arguments.Add($"orderBy: {orderValue}, orderField: \"{field}\"");
        return this;
    }

    public string Build()
    {
        var args = _arguments.Any() ? $"({string.Join(", ", _arguments)}) " : "";
        _query.Append(args);
        _query.Append(string.Join(" ", _fields));
        _query.Append(" }");
        return _query.ToString();
    }

    private string _FormatValue(object value)
    {
       
        if (value is string s)
        {
            return $"\"{s}\"";
        }
        if (value is bool b)
        {
            return b.ToString().ToLower();
        }
        return value.ToString();
    }
}

public class Program
{
    public static void Main(string[] args)
    {
        var builder = new GraphQLQueryBuilder("query", "GetUsers");

        var query = builder
            .AddFilter("status", "eq", "active")
            .AddSort("name", ascending: true)
            .AddPagination(first: 10, after: "opaqueCursor")
            .AddField("id")
            .AddField("name")
            .AddNestedField("profile", nested => nested
                .AddField("email")
                .AddField("avatar")
            )
            .AddNestedField("posts", nested => nested
                .AddField("title")
                .AddField("date")
                .AddSort("date", ascending: false)
                .AddPagination(first: 5)
            )
            .Build();

        Console.WriteLine(query);
       
    }
}