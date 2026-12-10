```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev    | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     22.38 ns |     0.432 ns |  0.024 ns |     1.52 |    0.01 | 0.0010 |      - |      80 B |        1.00 |
| DirectCall              |     14.70 ns |     1.648 ns |  0.090 ns |     1.00 |    0.00 | 0.0009 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 26,273.14 ns | 1,738.307 ns | 95.282 ns | 1,786.96 |   11.04 | 0.0610 | 0.0305 |    5287 B |       66.09 |
| GenericTypeConstruction |     90.47 ns |     0.780 ns |  0.043 ns |     6.15 |    0.03 | 0.0017 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     60.09 ns |    24.055 ns |  1.319 ns |     4.09 |    0.08 | 0.0017 |      - |     144 B |        1.80 |
