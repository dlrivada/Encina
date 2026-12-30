```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.548 μs | 0.2438 μs | 0.0134 μs |  1.00 |    2 | 0.0114 | 0.0095 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.040 μs | 0.1791 μs | 0.0098 μs |  0.67 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.055 μs | 0.2336 μs | 0.0128 μs |  0.68 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.011 μs | 0.1750 μs | 0.0096 μs |  0.65 |    1 | 0.0067 | 0.0057 |     592 B |        0.56 |
