```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.94 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 12,179.7 ns | 266,143.6 ns | 14,588.23 ns | 6,390.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    596.7 ns |  10,483.9 ns |    574.66 ns |   280.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  6,882.7 ns | 171,882.3 ns |  9,421.45 ns | 1,988.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    179.0 ns |   1,535.8 ns |     84.18 ns |   222.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    446.0 ns |   3,697.8 ns |    202.69 ns |   333.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    496.3 ns |   5,692.2 ns |    312.01 ns |   355.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    222.0 ns |   1,176.5 ns |     64.49 ns |   209.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  5,661.0 ns |  81,079.2 ns |  4,444.22 ns | 3,717.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  6,533.7 ns |  92,390.0 ns |  5,064.21 ns | 5,411.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  3,126.3 ns |  74,954.3 ns |  4,108.50 ns |   912.0 ns |      96 B |
