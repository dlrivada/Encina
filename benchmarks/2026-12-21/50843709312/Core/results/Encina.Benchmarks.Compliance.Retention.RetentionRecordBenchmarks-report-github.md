```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.40GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 2.216 μs | 0.1579 μs | 0.0087 μs |  1.00 |    2 | 0.0420 | 0.0191 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.436 μs | 0.0885 μs | 0.0049 μs |  0.65 |    1 | 0.0229 | 0.0210 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.416 μs | 0.1945 μs | 0.0107 μs |  0.64 |    1 | 0.0229 | 0.0210 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.398 μs | 0.1381 μs | 0.0076 μs |  0.63 |    1 | 0.0229 | 0.0210 |     576 B |        0.55 |
