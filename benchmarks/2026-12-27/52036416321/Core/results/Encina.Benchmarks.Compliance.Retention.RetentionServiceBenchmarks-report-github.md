```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                         | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,714.9 ns | 109.69 ns | 160.78 ns |  1.00 |    0.00 |    4 | 0.0725 | 0.0343 |    1280 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   934.5 ns |  34.40 ns |  51.48 ns |  0.55 |    0.06 |    1 | 0.0372 | 0.0191 |     640 B |        0.50 |
| &#39;Policy: get by ID&#39;                            | 1,436.9 ns |  35.04 ns |  52.45 ns |  0.85 |    0.09 |    3 | 0.0496 | 0.0248 |     864 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1,191.8 ns |  24.51 ns |  35.93 ns |  0.70 |    0.08 |    2 | 0.0381 | 0.0191 |     680 B |        0.53 |
