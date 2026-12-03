```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,323.1 ns | 1,627.1 ns | 89.19 ns |  1.00 |    0.00 |    2 | 0.0057 | 0.0038 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   921.8 ns |   603.2 ns | 33.07 ns |  0.70 |    0.05 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   986.1 ns |   708.8 ns | 38.85 ns |  0.75 |    0.05 |    1 | 0.0048 | 0.0038 |     440 B |        0.87 |
