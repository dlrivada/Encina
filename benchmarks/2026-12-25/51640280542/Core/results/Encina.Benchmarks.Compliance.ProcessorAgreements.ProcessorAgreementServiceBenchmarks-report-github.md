```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,154.5 ns | 2,101.2 ns | 115.17 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     352 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,128.4 ns |   830.2 ns |  45.51 ns |  0.98 |    0.10 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetDPA by ID (cached read)&#39;              | 1,002.7 ns | 1,179.2 ns |  64.63 ns |  0.87 |    0.09 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetActiveDPA by processor ID&#39;            |   941.9 ns |   648.9 ns |  35.57 ns |  0.82 |    0.08 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   942.5 ns |   798.9 ns |  43.79 ns |  0.82 |    0.08 |    1 | 0.0038 | 0.0029 |     400 B |        1.14 |
