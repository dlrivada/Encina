```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.809 μs | 0.1705 μs | 0.0093 μs |  1.00 |    0.00 |    2 | 0.0648 | 0.0324 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.281 μs | 0.1589 μs | 0.0087 μs |  0.71 |    0.01 |    1 | 0.0362 | 0.0172 |     608 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.248 μs | 0.1906 μs | 0.0104 μs |  0.69 |    0.01 |    1 | 0.0362 | 0.0172 |     608 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.251 μs | 0.6897 μs | 0.0378 μs |  0.69 |    0.02 |    1 | 0.0362 | 0.0172 |     608 B |        0.56 |
