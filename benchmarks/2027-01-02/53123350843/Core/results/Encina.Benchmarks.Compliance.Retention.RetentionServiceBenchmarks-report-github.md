```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1.852 μs | 0.1728 μs | 0.0095 μs |  1.00 |    2 | 0.0134 | 0.0114 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.026 μs | 0.1287 μs | 0.0071 μs |  0.55 |    1 | 0.0067 | 0.0057 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1.547 μs | 0.1044 μs | 0.0057 μs |  0.84 |    2 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.118 μs | 0.1478 μs | 0.0081 μs |  0.60 |    1 | 0.0076 | 0.0057 |     648 B |        0.53 |
