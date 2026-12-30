```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     20.70 ns |     1.830 ns |   0.100 ns |     1.47 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.07 ns |     0.707 ns |   0.039 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 55,426.92 ns | 8,009.759 ns | 439.042 ns | 3,938.86 |   28.61 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     92.61 ns |     4.182 ns |   0.229 ns |     6.58 |    0.02 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     57.34 ns |    13.974 ns |   0.766 ns |     4.07 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
