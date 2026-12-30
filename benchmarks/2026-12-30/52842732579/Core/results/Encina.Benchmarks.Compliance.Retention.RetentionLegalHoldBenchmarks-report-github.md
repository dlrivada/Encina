```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.78GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1.692 μs | 0.3151 μs | 0.0173 μs |  1.00 |    3 | 0.0362 | 0.0172 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1.404 μs | 0.4126 μs | 0.0226 μs |  0.83 |    2 | 0.0248 | 0.0229 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; | 1.153 μs | 0.3695 μs | 0.0203 μs |  0.68 |    1 | 0.0210 | 0.0191 |     544 B |        0.59 |
