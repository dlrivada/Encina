```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     17.78 ns |     2.047 ns |   0.112 ns |     1.45 |    0.05 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     12.26 ns |     8.156 ns |   0.447 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 17,450.45 ns | 3,551.229 ns | 194.655 ns | 1,424.06 |   47.30 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     66.27 ns |    15.269 ns |   0.837 ns |     5.41 |    0.18 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     43.75 ns |    11.118 ns |   0.609 ns |     3.57 |    0.12 | 0.0086 |      - |     144 B |        1.80 |
