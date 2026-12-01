```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Get assessment by ID (cached)&#39;                      | 1,061.1 ns | 598.2 ns | 32.79 ns |  1.00 |    0.00 |    1 | 0.0248 | 0.0229 |     424 B |        1.00 |
| &#39;Get assessment by request type (pipeline hot-path)&#39; |   932.2 ns | 195.7 ns | 10.73 ns |  0.88 |    0.03 |    1 | 0.0229 | 0.0219 |     408 B |        0.96 |
| &#39;Get expired assessments&#39;                            |   864.6 ns | 100.3 ns |  5.50 ns |  0.82 |    0.02 |    1 | 0.0229 | 0.0219 |     400 B |        0.94 |
| &#39;Get all assessments&#39;                                |   855.8 ns | 277.6 ns | 15.22 ns |  0.81 |    0.03 |    1 | 0.0229 | 0.0219 |     400 B |        0.94 |
