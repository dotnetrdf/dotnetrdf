/*
dotNetRDF is free and open source software licensed under the MIT License

-----------------------------------------------------------------------------

Copyright (c) 2009-2012 dotNetRDF Project (dotnetrdf-developer@lists.sf.net)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is furnished
to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

using System;
using System.Linq;
using VDS.RDF.Parsing;
using VDS.RDF.Query.Datasets;
using Xunit;

namespace VDS.RDF.Query;

public class Issue925Tests
{
    private static SparqlResultSet Execute(string query, IGraph graph = null)
    {
        var store = new TripleStore();
        if (graph != null) store.Add(graph);
        var processor = new LeviathanQueryProcessor(new InMemoryDataset(store, false));
        return (SparqlResultSet)processor.ProcessQuery(new SparqlQueryParser().ParseFromString(query));
    }

    [Fact]
    public void IntegerCastTruncatesFloat()
    {
        var result = Execute("SELECT (<http://www.w3.org/2001/XMLSchema#integer>(\"-7.875\"^^<http://www.w3.org/2001/XMLSchema#float>) AS ?i) {}");
        Assert.Equal("-7", Assert.IsAssignableFrom<ILiteralNode>(result.Single()["i"]).Value);
    }

    [Fact]
    public void GroupConcatDistinctDoesNotLeaveASeparator()
    {
        var result = Execute("ASK { { SELECT (GROUP_CONCAT(DISTINCT ?o) AS ?g) { VALUES ?o { \"1\" \"2\" \"1\" } } } FILTER(?g = \"1 2\" || ?g = \"2 1\") }");
        Assert.True(result.Result);
    }

    [Fact]
    public void MultipleHavingConditionsAreConjoined()
    {
        var graph = new Graph();
        StringParser.Parse(graph, """
            @prefix ex: <http://example.org/> .
            ex:mixed1 ex:p 1, 2 .
            ex:mixed2 ex:p 3, 4 .
            """);
        var result = Execute("SELECT ?s { ?s ?p ?o } GROUP BY ?s HAVING (COUNT(*) > 1) (COUNT(*) < 3)", graph);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void SampleAcceptsDistinct()
    {
        var result = Execute("ASK { { SELECT (SAMPLE(DISTINCT ?o) AS ?x) { VALUES ?o { 1.0 2.2 3.5 1.0 } } } FILTER(?x = 1.0 || ?x = 2.2 || ?x = 3.5) }");
        Assert.True(result.Result);
    }

    [Theory]
    [InlineData("REPLACE(\"Français\"@fr, \"[^a-z0-9]\", \"-\")", "-ran-ais", "fr")]
    [InlineData("STRAFTER(\"english\"@en, \"e\")", "nglish", "en")]
    [InlineData("STRAFTER(\"abc\"@en, \"b\")", "c", "en")]
    [InlineData("STRBEFORE(\"english\"@en, \"s\")", "engli", "en")]
    [InlineData("STRBEFORE(\"abc\"@en, \"b\")", "a", "en")]
    public void StringFunctionsPreserveLanguage(string expression, string value, string language)
    {
        var result = Execute($"SELECT ({expression} AS ?v) {{}}");
        var literal = Assert.IsAssignableFrom<ILiteralNode>(result.Single()["v"]);
        Assert.Equal(value, literal.Value);
        Assert.Equal(language, literal.Language);
    }

    [Fact]
    public void ZeroOrOnePathRequiresGraphMembership()
    {
        var result = Execute("SELECT * FROM <http://example.org/empty> { VALUES ?v { 1 } ?v <http://example.org/p>? ?v }");
        Assert.Empty(result);
    }
}
