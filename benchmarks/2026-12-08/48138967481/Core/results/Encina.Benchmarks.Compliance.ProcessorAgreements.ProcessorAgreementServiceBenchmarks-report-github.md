```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|------------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         |   856.8 ns | 1,432.56 ns | 78.52 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0029 |     368 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,062.3 ns |    49.14 ns |  2.69 ns |  1.25 |    0.10 |    1 | 0.0048 | 0.0038 |     440 B |        1.20 |
| &#39;GetDPA by ID (cached read)&#39;              | 1,002.8 ns |   523.65 ns | 28.70 ns |  1.18 |    0.10 |    1 | 0.0048 | 0.0038 |     440 B |        1.20 |
| &#39;GetActiveDPA by processor ID&#39;            |   938.2 ns | 1,054.57 ns | 57.80 ns |  1.10 |    0.11 |    1 | 0.0048 | 0.0038 |     440 B |        1.20 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   767.7 ns |   700.37 ns | 38.39 ns |  0.90 |    0.08 |    1 | 0.0038 | 0.0029 |     400 B |        1.09 |
