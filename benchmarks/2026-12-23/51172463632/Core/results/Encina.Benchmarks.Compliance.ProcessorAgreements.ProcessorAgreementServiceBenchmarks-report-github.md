```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,095.0 ns | 1,271.1 ns | 69.67 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     352 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,052.5 ns |   322.8 ns | 17.69 ns |  0.96 |    0.06 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetDPA by ID (cached read)&#39;              |   952.9 ns |   585.7 ns | 32.10 ns |  0.87 |    0.05 |    1 | 0.0038 | 0.0019 |     424 B |        1.20 |
| &#39;GetActiveDPA by processor ID&#39;            | 1,151.9 ns |   294.7 ns | 16.15 ns |  1.05 |    0.06 |    1 | 0.0048 | 0.0038 |     440 B |        1.25 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   904.5 ns |   553.0 ns | 30.31 ns |  0.83 |    0.05 |    1 | 0.0038 | 0.0029 |     400 B |        1.14 |
