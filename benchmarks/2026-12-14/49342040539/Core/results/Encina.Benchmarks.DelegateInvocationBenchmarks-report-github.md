```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     31.98 ns |      2.197 ns |   0.120 ns |     1.65 |    0.01 | 0.0010 |      80 B |        1.00 |
| DirectCall              |     19.42 ns |      2.692 ns |   0.148 ns |     1.00 |    0.00 | 0.0009 |      80 B |        1.00 |
| ExpressionCompilation   | 34,983.75 ns | 12,038.291 ns | 659.859 ns | 1,801.34 |   31.72 | 0.0610 |    5287 B |       66.09 |
| GenericTypeConstruction |    120.12 ns |      2.401 ns |   0.132 ns |     6.19 |    0.04 | 0.0017 |     144 B |        1.80 |
| MethodInfoInvoke        |     79.02 ns |      8.104 ns |   0.444 ns |     4.07 |    0.03 | 0.0017 |     144 B |        1.80 |
