```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.00 ns |     1.505 ns |   0.082 ns |     1.45 |    0.04 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     11.03 ns |     6.923 ns |   0.379 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 16,170.97 ns | 2,206.963 ns | 120.971 ns | 1,467.71 |   45.60 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     60.25 ns |     1.582 ns |   0.087 ns |     5.47 |    0.17 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     40.07 ns |    13.347 ns |   0.732 ns |     3.64 |    0.12 | 0.0086 |      - |     144 B |        1.80 |
