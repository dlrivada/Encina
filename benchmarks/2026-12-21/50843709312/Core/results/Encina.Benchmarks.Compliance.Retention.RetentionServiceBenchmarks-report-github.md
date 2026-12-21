```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,156.6 ns | 547.1 ns | 29.99 ns |  1.00 |    0.00 |    4 | 0.0725 | 0.0362 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   610.8 ns | 111.2 ns |  6.09 ns |  0.53 |    0.01 |    1 | 0.0372 | 0.0191 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            |   968.4 ns | 984.9 ns | 53.99 ns |  0.84 |    0.04 |    3 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           |   782.5 ns | 228.9 ns | 12.54 ns |  0.68 |    0.02 |    2 | 0.0381 | 0.0191 |     664 B |        0.55 |
