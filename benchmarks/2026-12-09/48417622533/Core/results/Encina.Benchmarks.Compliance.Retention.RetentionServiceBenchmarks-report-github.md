```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|------------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,229.0 ns | 1,548.80 ns | 84.89 ns |  1.00 |    0.00 |    3 | 0.0725 | 0.0362 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   629.2 ns |    78.63 ns |  4.31 ns |  0.51 |    0.03 |    1 | 0.0372 | 0.0191 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            |   959.2 ns |   440.63 ns | 24.15 ns |  0.78 |    0.05 |    2 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           |   864.3 ns |   941.15 ns | 51.59 ns |  0.71 |    0.05 |    2 | 0.0381 | 0.0191 |     664 B |        0.55 |
