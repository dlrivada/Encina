```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,826.8 ns | 1,787.2 ns |  97.96 ns |  1.00 |    0.00 |    3 | 0.0725 | 0.0362 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   924.2 ns |   199.4 ns |  10.93 ns |  0.51 |    0.02 |    1 | 0.0372 | 0.0191 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1,431.3 ns | 2,850.7 ns | 156.26 ns |  0.79 |    0.08 |    2 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1,230.1 ns | 2,168.2 ns | 118.85 ns |  0.67 |    0.06 |    2 | 0.0381 | 0.0191 |     648 B |        0.53 |
