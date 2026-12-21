```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,750.7 ns | 71,148.2 ns | 3,899.87 ns | 4,202.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   270.3 ns |    527.6 ns |    28.92 ns |   260.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,823.7 ns | 84,177.5 ns | 4,614.05 ns | 2,770.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   211.0 ns |  1,409.4 ns |    77.25 ns |   195.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   225.0 ns |  1,403.3 ns |    76.92 ns |   208.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   238.3 ns |  1,912.8 ns |   104.84 ns |   223.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   217.7 ns |  1,165.6 ns |    63.89 ns |   251.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,804.7 ns | 78,350.4 ns | 4,294.65 ns | 2,651.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,834.7 ns | 83,921.6 ns | 4,600.02 ns | 2,734.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,913.7 ns | 77,447.9 ns | 4,245.18 ns | 1,668.0 ns |      96 B |
