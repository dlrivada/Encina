```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.41GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1.788 μs | 0.1097 μs | 0.0060 μs |  1.00 |    2 | 0.0362 | 0.0172 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1.501 μs | 0.1031 μs | 0.0056 μs |  0.84 |    2 | 0.0248 | 0.0229 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; | 1.237 μs | 0.1432 μs | 0.0078 μs |  0.69 |    1 | 0.0210 | 0.0191 |     544 B |        0.59 |
