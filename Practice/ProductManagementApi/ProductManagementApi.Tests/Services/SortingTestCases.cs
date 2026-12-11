using System.Collections;

namespace ProductManagementApi.Tests.Services;

public class SortingTestCases : IEnumerable<object[]>
{
    //this is test data for [ClassData] attribute
    public IEnumerator<object[]> GetEnumerator() //create myultiple test cases
    {
        //yield returns a test case without needing to create and return an entire list
        yield return new object[] { "productname", false, "Apple" };
        yield return new object[] { "productname", true, "Orange" };
        yield return new object[] { "price", false, "Apple" };
        yield return new object[] { "price", true, "Orange" };
    }

    IEnumerator IEnumerable.GetEnumerator() //mplements the non-generic interface required by IEnumerable
    {
        return GetEnumerator(); //supports test cases one by one
    }
}