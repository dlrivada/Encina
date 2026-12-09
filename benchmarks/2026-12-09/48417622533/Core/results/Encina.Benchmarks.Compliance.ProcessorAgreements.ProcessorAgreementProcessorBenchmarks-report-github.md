```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,389.6 ns | 305.82 ns | 16.76 ns |  1.00 |    0.00 |    2 | 0.0057 | 0.0038 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   983.6 ns | 856.89 ns | 46.97 ns |  0.71 |    0.03 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   946.1 ns |  97.50 ns |  5.34 ns |  0.68 |    0.01 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
