```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev      | Median      | Allocated |
|--------------------------------------- |------------:|-------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    |  5,986.7 ns |  65,946.0 ns | 3,614.72 ns |  6,033.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    170.3 ns |   1,444.6 ns |    79.19 ns |    141.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  5,952.3 ns | 107,582.7 ns | 5,896.97 ns |  2,766.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    368.7 ns |   2,464.2 ns |   135.07 ns |    383.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    225.0 ns |     544.0 ns |    29.82 ns |    233.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    173.7 ns |   1,223.1 ns |    67.04 ns |    171.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    182.7 ns |     859.1 ns |    47.09 ns |    186.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 10,439.0 ns |  15,719.2 ns |   861.62 ns | 10,103.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  5,231.0 ns |  81,576.5 ns | 4,471.48 ns |  3,065.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  4,585.0 ns |  92,646.2 ns | 5,078.25 ns |  2,152.0 ns |      96 B |
