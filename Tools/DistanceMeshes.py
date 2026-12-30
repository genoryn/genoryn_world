"""Build lower-cost distance meshes from the game's rig-space garments.
Requires numpy, scipy and fast-simplification 0.2.0. No source meshes are overwritten.
Run from the project root.
"""
import sys
from pathlib import Path
from struct import unpack,pack
import numpy as np
from scipy.spatial import cKDTree
import fast_simplification as fs

assets=Path('Game/Assets/Resources')
def reduce(src,out,ratio):
    with (assets/(src+'.bytes')).open('rb') as r,(assets/(out+'.bytes')).open('wb') as w:
        header=r.read(4)
        w.write(header)
        for j in range(unpack('<i',header)[0]):
            tag=r.read(1)
            part=r.read(tag[0])
            v,i=unpack('<ii',r.read(8))
            d=np.frombuffer(r.read(36*v),'<f4').reshape(-1,9)
            tri=np.frombuffer(r.read(i*4),'<i4').reshape(-1,3)
            groups,idx=np.unique(d[:,6:9],axis=0,return_inverse=True)
            vertices=[]
            faces=[]
            start=0
            for k,col in enumerate(groups):
                group=tri[idx.ravel()[tri[:,0]]==k]
                if not len(group):continue
                ids,faces0=np.unique(group.ravel(),return_inverse=True)
                vertices0=d[ids]
                points=vertices0[:,:3].astype('float64')
                f=faces0.reshape(-1,3).astype('int32')
                target=max(16,round(len(f)*ratio))
                if out=='ElderFar' and col[1]==7 and len(f)>2000:
                    # Preserve the beard silhouette and underlay, thin subpixel strands.
                    from scipy.sparse import coo_matrix
                    from scipy.sparse.csgraph import connected_components
                    mesh=coo_matrix((np.ones(f.size),(f.ravel(),np.roll(f,1,axis=1).ravel())),shape=(len(points),len(points)))
                    count,comp=connected_components(mesh,directed=False)
                    sizes=np.bincount(comp)
                    keep=(sizes>480)|(np.arange(count)%14==0)
                    chosen=f[keep[comp[f[:,0]]]]
                    indices,local=np.unique(chosen.ravel(),return_inverse=True)
                    f=local.reshape(-1,3).astype('int32')
                    points=points[indices]
                    vertices0=vertices0[indices]
                    target=min(target,3800)
                if target<len(f):
                    p,t=fs.simplify(points,f,target_count=target,agg=6)
                else:p,t=points,f
                if len(t)==0:continue
                dist,nb=cKDTree(points).query(p,k=min(3,len(points)))
                wgt=1/(1e-7+dist**2)
                normals=(vertices0[nb,3:6]*wgt[:,:,None]).sum(axis=1)
                normals/=np.maximum(1e-10,np.linalg.norm(normals,axis=1)[:,None])
                outpts=np.column_stack((p,normals,np.broadcast_to(col,(len(p),3))))
                assert np.isfinite(outpts).all() and np.max(abs(p))<3
                vertices.append(outpts)
                faces.append(t+start)
                start+=len(p)
            a=np.vstack(vertices).astype('<f4')
            f=np.vstack(faces).astype('<i4')
            assert f.max()<len(a) and f.min()>=0
            w.write(tag+part+pack('<ii',len(a),f.size)+a.tobytes()+f.tobytes())
    print(out,(assets/(out+'.bytes')).stat().st_size)
if __name__=='__main__':
    reduce('PassengerFar','PassengerVista',.153)
    reduce('Elder','ElderFar',.052)
