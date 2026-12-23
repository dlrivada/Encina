```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     27.42 ns |     0.992 ns |   0.054 ns |     1.35 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     20.26 ns |     1.676 ns |   0.092 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 93,301.80 ns | 1,983.078 ns | 108.699 ns | 4,605.34 |   18.70 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    110.76 ns |     5.180 ns |   0.284 ns |     5.47 |    0.02 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     71.02 ns |    15.744 ns |   0.863 ns |     3.51 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
