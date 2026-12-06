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
using System.IO;
using System.Linq;
using VDS.RDF.Nodes;
using Xunit;
using VDS.RDF.Parsing;
using VDS.RDF.Query.Expressions.Functions.Sparql.Numeric;

namespace VDS.RDF.Query;

/// <summary>
/// Summary description for SparqlNewFunctions
/// </summary>

public class SparqlNewFunctions
{
    [Fact]
    public void SparqlFunctionsIsNumeric()
    {
        var g = new Graph();
        IUriNode subj = g.CreateUriNode(new Uri("http://example.org/subject"));
        IUriNode pred = g.CreateUriNode(new Uri("http://example.org/predicate"));

        g.Assert(subj, pred, (12).ToLiteral(g));
        g.Assert(subj, pred, g.CreateLiteralNode("12"));
        g.Assert(subj, pred, g.CreateLiteralNode("12", new Uri(XmlSpecsHelper.XmlSchemaDataTypeNonNegativeInteger)));
        g.Assert(subj, pred, g.CreateLiteralNode("12", new Uri(XmlSpecsHelper.XmlSchemaDataTypeNonPositiveInteger)));
        g.Assert(subj, pred, g.CreateLiteralNode("1200", new Uri(XmlSpecsHelper.XmlSchemaDataTypeByte)));
        g.Assert(subj, pred, ((byte)50).ToLiteral(g));
        g.Assert(subj, pred, g.CreateLiteralNode("-50", new Uri(XmlSpecsHelper.XmlSchemaDataTypeByte)));
        g.Assert(subj, pred, g.CreateLiteralNode("-50", new Uri(XmlSpecsHelper.XmlSchemaDataTypeUnsignedByte)));
        g.Assert(subj, pred, g.CreateUriNode(new Uri("http://example.org")));

        var store = new TripleStore();
        store.Add(g);

        var parser = new SparqlQueryParser();
        SparqlQuery q = parser.ParseFromString("SELECT ?obj (IsNumeric(?obj) AS ?IsNumeric) WHERE { ?s ?p ?obj }");

        var processor = new LeviathanQueryProcessor(store);
        var results = processor.ProcessQuery(q);

        Assert.True(results is SparqlResultSet, "Result should be a SPARQL Result Set");
        TestTools.ShowResults(results);
    }

    [Fact]
    public void SparqlFunctionsNow()
    {
        var parser = new SparqlQueryParser();
        SparqlQuery q = parser.ParseFromFile(Path.Combine("resources", "now01.rq"));
        var store = new TripleStore();
        var processor = new LeviathanQueryProcessor(store);
        if (processor.ProcessQuery(q) is SparqlResultSet results)
        {
            Assert.True(results.Result, "Result should be true");
        }
        else
        {
            Assert.Fail("Expected a non-null result");
        }
    }

    [Fact]
    public void SparqlFunctionsRand()
    {
        const string query = "SELECT ?s (RAND() AS ?rand) WHERE { ?s ?p ?o } ORDER BY ?rand";
        var g = new Graph();
        g.LoadFromFile(Path.Combine("resources", "InferenceTest.ttl"));

        object results = g.ExecuteQuery(query);
        Assert.IsType<SparqlResultSet>(results, exactMatch: false);
    }

    [Fact]
    public void RandFunctionCachesResultAgainstBindingId()
    {
        var rand = new RandFunction();
        var context = new SparqlEvaluationContext(null, null, new LeviathanQueryOptions());
        var processor = new LeviathanExpressionProcessor(new LeviathanQueryOptions(), null);
        IValuedNode resultNode = rand.Accept(processor, context, 0);
        IValuedNode repeatResultNode = rand.Accept(processor, context, 0);
        Assert.Same(resultNode, repeatResultNode);
    }

    [Theory]
    [InlineData("ENCODE_FOR_URI", "\"Los Angeles\"", "Los%20Angeles")]
    [InlineData("ENCODE_FOR_URI", "\"Los Angeles\"@en", "Los%20Angeles")]
    [InlineData("ENCODE_FOR_URI", "\"Los Angeles\"^^<http://www.w3.org/2001/XMLSchema#string>", "Los%20Angeles")]
    [InlineData("ENCODE_FOR_URI", "\"a b/c:d\"", "a%20b%2Fc%3Ad")]
    [InlineData("ENCODE_FOR_URI", "\"~bébé\"", "~b%C3%A9b%C3%A9")]
    [InlineData("ENCODE_FOR_URI", "\"?x=1&y=#z\"", "%3Fx%3D1%26y%3D%23z")]
    [InlineData("ENCODE_FOR_URI", "\"A-Za-z0-9-_.~\"", "A-Za-z0-9-_.~")]
    [InlineData("fn:encode-for-uri", "\"Los Angeles\"", "Los%20Angeles")]
    [InlineData("fn:encode-for-uri", "\"a b/c:d\"", "a%20b%2Fc%3Ad")]
    [InlineData("fn:encode-for-uri", "\"~bébé\"", "~b%C3%A9b%C3%A9")]
    [InlineData("fn:encode-for-uri", "\"?x=1&y=#z\"", "%3Fx%3D1%26y%3D%23z")]
    [InlineData("fn:encode-for-uri", "\"A-Za-z0-9-_.~\"", "A-Za-z0-9-_.~")]
    public void SparqlFunctionsEncodeForUri(string function, string argument, string expectedValue)
    {
        var parser = new SparqlQueryParser();
        var query = parser.ParseFromString($$"""
            PREFIX fn: <http://www.w3.org/2005/xpath-functions#>

            SELECT ?actual {
                BIND({{function}}({{argument}}) AS ?actual)
            }
            """);
        var processor = new LeviathanQueryProcessor(new TripleStore());
        var results = (SparqlResultSet)processor.ProcessQuery(query);
        var actual = results.Single()["actual"];
        var expected = new LiteralNode(expectedValue);

        Assert.Equal(expected, actual);
    }
}
