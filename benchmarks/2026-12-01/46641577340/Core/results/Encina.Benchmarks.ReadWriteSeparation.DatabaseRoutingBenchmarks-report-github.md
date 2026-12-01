```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,922.7 ns | 49,228.0 ns | 2,698.35 ns | 4,031.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   408.7 ns |  6,738.1 ns |   369.34 ns |   205.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,939.3 ns | 77,899.7 ns | 4,269.94 ns | 1,824.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   183.7 ns |  1,751.8 ns |    96.02 ns |   138.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   333.0 ns |  3,387.0 ns |   185.66 ns |   315.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   356.7 ns |  1,329.2 ns |    72.86 ns |   325.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   364.7 ns |  3,781.4 ns |   207.27 ns |   400.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,778.7 ns | 48,452.1 ns | 2,655.82 ns | 3,371.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 6,014.3 ns | 69,072.4 ns | 3,786.09 ns | 5,720.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 5,056.7 ns | 60,860.5 ns | 3,335.97 ns | 5,503.0 ns |      96 B |
