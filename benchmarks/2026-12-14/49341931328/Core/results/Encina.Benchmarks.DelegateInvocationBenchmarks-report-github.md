```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev    | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     32.71 ns |     0.385 ns |  0.021 ns |     1.64 |    0.10 | 0.0010 |      80 B |        1.00 |
| DirectCall              |     19.98 ns |    27.939 ns |  1.531 ns |     1.00 |    0.00 | 0.0009 |      80 B |        1.00 |
| ExpressionCompilation   | 33,574.84 ns | 1,737.388 ns | 95.232 ns | 1,686.99 |  107.34 | 0.0610 |    5287 B |       66.09 |
| GenericTypeConstruction |    120.00 ns |     8.535 ns |  0.468 ns |     6.03 |    0.38 | 0.0017 |     144 B |        1.80 |
| MethodInfoInvoke        |     77.89 ns |     2.029 ns |  0.111 ns |     3.91 |    0.25 | 0.0017 |     144 B |        1.80 |
