```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    |  4,713.7 ns |  67,315.5 ns |  3,689.79 ns | 2,674.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    214.0 ns |     641.7 ns |     35.17 ns |   210.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  3,945.7 ns |  61,076.2 ns |  3,347.79 ns | 2,263.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    197.0 ns |     280.9 ns |     15.39 ns |   201.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    160.7 ns |     310.9 ns |     17.04 ns |   170.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    170.0 ns |     182.4 ns |     10.00 ns |   170.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    263.3 ns |   1,344.8 ns |     73.71 ns |   290.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  4,166.3 ns |  59,456.1 ns |  3,258.99 ns | 2,494.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  4,229.7 ns |  57,852.7 ns |  3,171.10 ns | 2,734.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 12,201.7 ns | 310,143.6 ns | 17,000.02 ns | 2,714.0 ns |      96 B |
