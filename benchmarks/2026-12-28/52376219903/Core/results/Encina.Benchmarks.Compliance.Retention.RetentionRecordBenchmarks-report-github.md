```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.74GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.838 μs | 0.4472 μs | 0.0245 μs |  1.00 |    0.00 |    2 | 0.0629 | 0.0305 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.326 μs | 1.2680 μs | 0.0695 μs |  0.72 |    0.03 |    1 | 0.0343 | 0.0172 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.326 μs | 1.1617 μs | 0.0637 μs |  0.72 |    0.03 |    1 | 0.0343 | 0.0172 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.284 μs | 0.1186 μs | 0.0065 μs |  0.70 |    0.01 |    1 | 0.0343 | 0.0172 |     576 B |        0.55 |
