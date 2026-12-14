```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,202.1 ns | 2,061.5 ns | 113.00 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     352 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,055.1 ns |   809.8 ns |  44.39 ns |  0.88 |    0.08 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetDPA by ID (cached read)&#39;              |   946.3 ns |   849.5 ns |  46.57 ns |  0.79 |    0.07 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetActiveDPA by processor ID&#39;            |   927.2 ns |   839.6 ns |  46.02 ns |  0.78 |    0.07 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   900.0 ns |   583.9 ns |  32.01 ns |  0.75 |    0.06 |    1 | 0.0038 | 0.0029 |     400 B |        1.14 |
