```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.744 μs | 0.9325 μs | 0.0511 μs |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.049 μs | 0.2365 μs | 0.0130 μs |  0.60 |    0.02 |    1 | 0.0057 | 0.0038 |     608 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.026 μs | 0.4515 μs | 0.0247 μs |  0.59 |    0.02 |    1 | 0.0057 | 0.0038 |     608 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.005 μs | 0.2220 μs | 0.0122 μs |  0.58 |    0.02 |    1 | 0.0057 | 0.0038 |     608 B |        0.56 |
