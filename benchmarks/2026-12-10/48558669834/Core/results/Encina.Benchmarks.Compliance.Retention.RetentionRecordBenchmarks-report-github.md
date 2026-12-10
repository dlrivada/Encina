```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 2.153 μs | 0.2160 μs | 0.0118 μs |  1.00 |    2 | 0.0114 | 0.0076 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.302 μs | 0.0602 μs | 0.0033 μs |  0.60 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.277 μs | 0.3200 μs | 0.0175 μs |  0.59 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.261 μs | 0.6602 μs | 0.0362 μs |  0.59 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
