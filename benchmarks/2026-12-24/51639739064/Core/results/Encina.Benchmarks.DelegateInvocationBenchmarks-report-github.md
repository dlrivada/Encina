```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     29.85 ns |     4.057 ns |   0.222 ns |     1.31 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     22.86 ns |     4.206 ns |   0.231 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,813.91 ns | 3,220.709 ns | 176.538 ns | 4,190.84 |   37.36 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    117.26 ns |     8.382 ns |   0.459 ns |     5.13 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     75.00 ns |    13.574 ns |   0.744 ns |     3.28 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
