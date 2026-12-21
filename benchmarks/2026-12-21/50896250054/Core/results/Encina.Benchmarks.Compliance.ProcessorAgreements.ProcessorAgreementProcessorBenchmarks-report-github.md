```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,401.9 ns | 208.5 ns | 11.43 ns |  1.00 |    0.00 |    2 | 0.0057 | 0.0038 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   921.9 ns | 814.4 ns | 44.64 ns |  0.66 |    0.03 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   913.3 ns | 826.7 ns | 45.31 ns |  0.65 |    0.03 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
