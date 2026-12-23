```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.76GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID&#39;                               | 1.271 μs | 0.4224 μs | 0.0232 μs |  1.00 |    0.00 |    1 | 0.0153 | 0.0134 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; | 1.168 μs | 0.1654 μs | 0.0091 μs |  0.92 |    0.02 |    1 | 0.0153 | 0.0134 |     392 B |        0.92 |
| &#39;Get expired assessments&#39;                            | 1.095 μs | 0.6668 μs | 0.0365 μs |  0.86 |    0.03 |    1 | 0.0153 | 0.0134 |     384 B |        0.91 |
| &#39;Get all assessments&#39;                                | 1.094 μs | 0.7418 μs | 0.0407 μs |  0.86 |    0.03 |    1 | 0.0153 | 0.0134 |     384 B |        0.91 |
