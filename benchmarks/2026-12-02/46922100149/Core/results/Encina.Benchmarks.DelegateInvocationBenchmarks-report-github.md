```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     41.31 ns |     3.368 ns |   0.185 ns |     1.38 |    0.02 | 0.0044 |     112 B |        1.00 |
| DirectCall              |     29.84 ns |     7.691 ns |   0.422 ns |     1.00 |    0.00 | 0.0045 |     112 B |        1.00 |
| ExpressionCompilation   | 65,883.14 ns | 6,110.876 ns | 334.958 ns | 2,208.43 |   28.93 | 0.1221 |    5270 B |       47.05 |
| GenericTypeConstruction |    127.38 ns |    15.550 ns |   0.852 ns |     4.27 |    0.06 | 0.0069 |     176 B |        1.57 |
| MethodInfoInvoke        |     86.03 ns |     5.037 ns |   0.276 ns |     2.88 |    0.04 | 0.0069 |     176 B |        1.57 |
