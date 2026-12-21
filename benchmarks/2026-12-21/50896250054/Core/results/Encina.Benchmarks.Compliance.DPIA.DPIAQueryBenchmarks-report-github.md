```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID&#39;                               | 1.201 μs | 0.0517 μs | 0.0028 μs |  1.00 |    0.00 |    1 | 0.0153 | 0.0134 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; | 1.111 μs | 0.4206 μs | 0.0231 μs |  0.93 |    0.02 |    1 | 0.0153 | 0.0134 |     392 B |        0.92 |
| &#39;Get expired assessments&#39;                            | 1.037 μs | 0.5920 μs | 0.0324 μs |  0.86 |    0.02 |    1 | 0.0153 | 0.0134 |     384 B |        0.91 |
| &#39;Get all assessments&#39;                                | 1.040 μs | 0.8111 μs | 0.0445 μs |  0.87 |    0.03 |    1 | 0.0153 | 0.0134 |     384 B |        0.91 |
