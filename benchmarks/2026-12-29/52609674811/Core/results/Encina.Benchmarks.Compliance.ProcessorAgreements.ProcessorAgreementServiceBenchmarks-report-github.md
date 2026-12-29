```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;HasValidDPA (pipeline hot-path)&#39;         |   905.9 ns | 1,308.5 ns | 71.73 ns |  1.00 |    0.00 |    1 | 0.0038 | 0.0019 |     352 B |        1.00 |
| &#39;ValidateDPA (detailed compliance check)&#39; | 1,105.9 ns | 1,068.5 ns | 58.57 ns |  1.23 |    0.10 |    1 | 0.0048 | 0.0038 |     440 B |        1.25 |
| &#39;GetDPA by ID (cached read)&#39;              |   919.5 ns |   412.8 ns | 22.62 ns |  1.02 |    0.07 |    1 | 0.0048 | 0.0038 |     440 B |        1.25 |
| &#39;GetActiveDPA by processor ID&#39;            |   957.7 ns |   488.1 ns | 26.75 ns |  1.06 |    0.08 |    1 | 0.0048 | 0.0038 |     440 B |        1.25 |
| &#39;GetExpiringDPAs (filtered scan)&#39;         |   783.2 ns |   569.9 ns | 31.24 ns |  0.87 |    0.07 |    1 | 0.0038 | 0.0029 |     400 B |        1.14 |
