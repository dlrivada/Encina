```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                               | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1.888 μs | 0.6661 μs | 0.0365 μs |  1.00 |    2 | 0.0114 | 0.0095 |    1056 B |        1.00 |
| &#39;Record: mark expired&#39;               | 1.141 μs | 0.1302 μs | 0.0071 μs |  0.60 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark deleted (terminal)&#39;    | 1.104 μs | 0.1378 μs | 0.0076 μs |  0.58 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
| &#39;Record: mark anonymized (terminal)&#39; | 1.118 μs | 0.4183 μs | 0.0229 μs |  0.59 |    1 | 0.0057 | 0.0038 |     576 B |        0.55 |
