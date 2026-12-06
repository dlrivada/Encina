```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         | 1,278.1 ns | 29.72 ns | 44.49 ns |  1.00 |    0.00 |    2 | 0.0210 | 0.0191 |     384 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,350.0 ns | 24.47 ns | 35.86 ns |  1.06 |    0.05 |    2 | 0.0248 | 0.0229 |     456 B |        1.19 |
| &#39;GetDPA by ID (cached read)&#39;              | 1,233.5 ns | 33.18 ns | 48.63 ns |  0.97 |    0.05 |    2 | 0.0248 | 0.0229 |     456 B |        1.19 |
| &#39;GetActiveDPA by processor ID&#39;            | 1,183.0 ns | 22.19 ns | 33.21 ns |  0.93 |    0.04 |    2 | 0.0248 | 0.0229 |     456 B |        1.19 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   989.3 ns | 19.05 ns | 28.51 ns |  0.77 |    0.03 |    1 | 0.0229 | 0.0219 |     400 B |        1.04 |
