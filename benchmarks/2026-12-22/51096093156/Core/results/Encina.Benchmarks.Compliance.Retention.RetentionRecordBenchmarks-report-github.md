```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.662 μs | 0.3543 μs | 0.0194 μs |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.025 μs | 1.0435 μs | 0.0572 μs |  0.62 |    0.03 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.110 μs | 0.4725 μs | 0.0259 μs |  0.67 |    0.02 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.139 μs | 0.8400 μs | 0.0460 μs |  0.69 |    0.02 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
