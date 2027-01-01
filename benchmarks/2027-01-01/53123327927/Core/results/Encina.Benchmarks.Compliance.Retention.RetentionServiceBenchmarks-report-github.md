```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 2.062 μs | 0.8608 μs | 0.0472 μs |  1.00 |    0.00 |    4 | 0.0114 | 0.0076 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.078 μs | 0.1517 μs | 0.0083 μs |  0.52 |    0.01 |    1 | 0.0057 | 0.0038 |     624 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.643 μs | 0.3817 μs | 0.0209 μs |  0.80 |    0.02 |    3 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1.320 μs | 0.4080 μs | 0.0224 μs |  0.64 |    0.02 |    2 | 0.0076 | 0.0057 |     648 B |        0.53 |
