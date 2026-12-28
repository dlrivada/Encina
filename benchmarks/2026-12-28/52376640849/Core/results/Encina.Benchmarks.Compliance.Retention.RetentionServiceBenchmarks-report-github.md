```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1.876 μs | 0.5637 μs | 0.0309 μs |  1.00 |    0.00 |    3 | 0.0134 | 0.0114 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.019 μs | 0.6817 μs | 0.0374 μs |  0.54 |    0.02 |    1 | 0.0067 | 0.0057 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1.505 μs | 1.9200 μs | 0.1052 μs |  0.80 |    0.05 |    2 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.093 μs | 0.7091 μs | 0.0389 μs |  0.58 |    0.02 |    1 | 0.0076 | 0.0057 |     648 B |        0.53 |
