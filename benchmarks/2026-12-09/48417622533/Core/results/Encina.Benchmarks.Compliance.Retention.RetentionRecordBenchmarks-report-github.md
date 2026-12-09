```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 2.240 μs | 1.4521 μs | 0.0796 μs |  1.00 |    0.00 |    2 | 0.0610 | 0.0305 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.466 μs | 0.7285 μs | 0.0399 μs |  0.65 |    0.03 |    1 | 0.0343 | 0.0172 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.484 μs | 0.3235 μs | 0.0177 μs |  0.66 |    0.02 |    1 | 0.0343 | 0.0172 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.368 μs | 0.1259 μs | 0.0069 μs |  0.61 |    0.02 |    1 | 0.0343 | 0.0172 |     576 B |        0.55 |
