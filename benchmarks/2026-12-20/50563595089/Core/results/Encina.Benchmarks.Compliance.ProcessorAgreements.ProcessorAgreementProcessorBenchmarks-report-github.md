```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean       | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,317.1 ns | 92.60 ns | 138.59 ns |  1.00 |    0.00 |    2 | 0.0057 | 0.0038 |     536 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   968.0 ns | 53.43 ns |  79.97 ns |  0.74 |    0.10 |    1 | 0.0048 | 0.0038 |     440 B |        0.82 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   936.4 ns | 36.74 ns |  53.86 ns |  0.72 |    0.09 |    1 | 0.0048 | 0.0038 |     440 B |        0.82 |
