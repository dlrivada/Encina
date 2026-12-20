```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,110.8 ns | 34.61 ns | 49.63 ns |  1.00 |    0.00 |    2 | 0.0210 | 0.0191 |     384 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,327.2 ns | 47.81 ns | 70.08 ns |  1.20 |    0.08 |    3 | 0.0248 | 0.0229 |     456 B |        1.19 |
| &#39;GetDPA by ID (cached read)&#39;              | 1,073.7 ns | 56.16 ns | 82.32 ns |  0.97 |    0.08 |    2 | 0.0248 | 0.0229 |     456 B |        1.19 |
| &#39;GetActiveDPA by processor ID&#39;            | 1,010.2 ns | 22.66 ns | 32.50 ns |  0.91 |    0.05 |    2 | 0.0248 | 0.0238 |     440 B |        1.15 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   841.0 ns | 24.69 ns | 36.19 ns |  0.76 |    0.05 |    1 | 0.0229 | 0.0210 |     416 B |        1.08 |
