```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1.734 μs | 0.3545 μs | 0.0194 μs |  1.00 |    0.00 |    2 | 0.0191 | 0.0172 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         | 1.199 μs | 0.1172 μs | 0.0064 μs |  0.69 |    0.01 |    1 | 0.0153 | 0.0134 |     424 B |        0.84 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; | 1.144 μs | 0.5580 μs | 0.0306 μs |  0.66 |    0.02 |    1 | 0.0153 | 0.0134 |     424 B |        0.84 |
