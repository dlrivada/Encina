```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error     | StdDev   | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|----------:|---------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;RegisterProcessor (new processor)&#39;        | 1,453.5 ns | 377.53 ns | 20.69 ns |  1.00 |    2 | 0.0286 | 0.0267 |     504 B |        1.00 |
| &#39;GetProcessor by ID (cached read)&#39;         |   927.6 ns | 351.94 ns | 19.29 ns |  0.64 |    1 | 0.0248 | 0.0238 |     440 B |        0.87 |
| &#39;GetFullSubProcessorChain (BFS traversal)&#39; |   903.3 ns |  73.16 ns |  4.01 ns |  0.62 |    1 | 0.0248 | 0.0238 |     440 B |        0.87 |
