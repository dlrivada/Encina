```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,550.9 ns | 661.1 ns | 36.24 ns |  1.00 |    0.00 |    3 | 0.0725 | 0.0362 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   899.0 ns | 560.8 ns | 30.74 ns |  0.58 |    0.02 |    1 | 0.0372 | 0.0191 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1,291.6 ns | 708.4 ns | 38.83 ns |  0.83 |    0.03 |    2 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1,116.0 ns | 142.6 ns |  7.82 ns |  0.72 |    0.02 |    2 | 0.0381 | 0.0191 |     648 B |        0.53 |
