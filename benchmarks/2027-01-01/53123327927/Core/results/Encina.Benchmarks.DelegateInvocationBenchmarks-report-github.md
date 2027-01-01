```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.39 ns |      2.078 ns |     0.114 ns |     1.66 |    0.08 | 0.0010 |      - |      80 B |        1.00 |
| DirectCall              |     12.90 ns |     13.239 ns |     0.726 ns |     1.00 |    0.00 | 0.0009 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 26,187.68 ns | 29,256.737 ns | 1,603.660 ns | 2,035.16 |  148.41 | 0.0610 | 0.0305 |    5287 B |       66.09 |
| GenericTypeConstruction |     83.85 ns |     29.380 ns |     1.610 ns |     6.52 |    0.34 | 0.0017 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     53.94 ns |     16.920 ns |     0.927 ns |     4.19 |    0.22 | 0.0017 |      - |     144 B |        1.80 |
