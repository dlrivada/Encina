```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev    | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.13 ns |     2.702 ns |  0.148 ns |     1.56 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     10.34 ns |     2.083 ns |  0.114 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 15,661.24 ns | 1,725.595 ns | 94.586 ns | 1,515.39 |   16.47 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     59.54 ns |    15.783 ns |  0.865 ns |     5.76 |    0.09 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     38.10 ns |     4.307 ns |  0.236 ns |     3.69 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
