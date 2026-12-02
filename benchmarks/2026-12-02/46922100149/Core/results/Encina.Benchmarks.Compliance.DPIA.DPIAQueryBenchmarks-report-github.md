```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID (cached)&#39;                      | 1,160.1 ns | 283.0 ns | 15.51 ns |  1.00 |    0.00 |    1 | 0.0153 | 0.0134 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; | 1,081.9 ns | 209.4 ns | 11.48 ns |  0.93 |    0.01 |    1 | 0.0153 | 0.0134 |     392 B |        0.92 |
| &#39;Get expired assessments&#39;                            | 1,021.8 ns | 824.7 ns | 45.21 ns |  0.88 |    0.04 |    1 | 0.0153 | 0.0134 |     384 B |        0.91 |
| &#39;Get all assessments&#39;                                |   978.8 ns | 962.9 ns | 52.78 ns |  0.84 |    0.04 |    1 | 0.0153 | 0.0134 |     384 B |        0.91 |
