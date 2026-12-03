```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.83 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.717 μs | 1.2383 μs | 0.0679 μs |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.108 μs | 0.3586 μs | 0.0197 μs |  0.65 |    0.02 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.124 μs | 0.1030 μs | 0.0056 μs |  0.66 |    0.02 |    1 | 0.0067 | 0.0057 |     624 B |        0.57 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.027 μs | 0.1757 μs | 0.0096 μs |  0.60 |    0.02 |    1 | 0.0057 | 0.0038 |     608 B |        0.56 |
