```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.05 ns |      1.551 ns |     0.085 ns |     1.48 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.27 ns |      1.626 ns |     0.089 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 56,361.52 ns | 22,681.190 ns | 1,243.233 ns | 3,950.90 |   78.44 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     96.03 ns |     35.529 ns |     1.947 ns |     6.73 |    0.12 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     60.01 ns |     11.024 ns |     0.604 ns |     4.21 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
