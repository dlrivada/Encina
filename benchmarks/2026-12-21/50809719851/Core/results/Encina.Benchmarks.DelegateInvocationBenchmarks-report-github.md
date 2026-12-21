```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     31.75 ns |      4.239 ns |     0.232 ns |     1.33 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     23.92 ns |      1.940 ns |     0.106 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 96,007.20 ns | 25,889.271 ns | 1,419.078 ns | 4,013.38 |   53.65 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    116.94 ns |     23.266 ns |     1.275 ns |     4.89 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     77.94 ns |     10.291 ns |     0.564 ns |     3.26 |    0.02 | 0.0086 |      - |     144 B |        1.80 |
